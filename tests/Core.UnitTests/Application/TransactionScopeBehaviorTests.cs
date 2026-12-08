using System.Transactions;
using Core.Application.Pipelines.Transaction;
using MediatR;

namespace Core.UnitTests.Application;

/// <summary>
/// Davranış, ortam transaction'ına kaydolan sahte bir kaynakla doğrulanır: veritabanı bağlantısı da
/// ortam transaction'ına aynı şekilde kaydolur, onay/geri alma kararı aynıdır.
/// </summary>
public sealed class TransactionScopeBehaviorTests
{
    public sealed record SaveInvoice : IRequest<int>, ITransactionalRequest;

    private sealed class RecordingResource : IEnlistmentNotification
    {
        public bool Committed { get; private set; }
        public bool RolledBack { get; private set; }

        public void Prepare(PreparingEnlistment preparingEnlistment) => preparingEnlistment.Prepared();

        public void Commit(Enlistment enlistment)
        {
            Committed = true;
            enlistment.Done();
        }

        public void Rollback(Enlistment enlistment)
        {
            RolledBack = true;
            enlistment.Done();
        }

        public void InDoubt(Enlistment enlistment) => enlistment.Done();
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handler_basariliysa_transaction_onaylanir()
    {
        var resource = new RecordingResource();
        var behavior = new TransactionScopeBehavior<SaveInvoice, int>();

        var result = await behavior.Handle(new SaveInvoice(), async _ =>
        {
            await Task.Yield(); // async akışta ortam transaction'ı korunmalı
            Transaction.Current.Should().NotBeNull();
            Transaction.Current!.EnlistVolatile(resource, EnlistmentOptions.None);
            return 7;
        }, Ct);

        result.Should().Be(7);
        resource.Committed.Should().BeTrue();
        resource.RolledBack.Should().BeFalse();
        Transaction.Current.Should().BeNull();
    }

    [Fact]
    public async Task Handler_hata_firlatirsa_transaction_geri_alinir_ve_hata_iletilir()
    {
        var resource = new RecordingResource();
        var behavior = new TransactionScopeBehavior<SaveInvoice, int>();

        var act = () => behavior.Handle(new SaveInvoice(), async _ =>
        {
            await Task.Yield();
            Transaction.Current!.EnlistVolatile(resource, EnlistmentOptions.None);
            throw new InvalidOperationException("ikinci kayıt başarısız");
        }, Ct);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("ikinci kayıt başarısız");
        resource.RolledBack.Should().BeTrue();
        resource.Committed.Should().BeFalse();
        Transaction.Current.Should().BeNull();
    }
}
