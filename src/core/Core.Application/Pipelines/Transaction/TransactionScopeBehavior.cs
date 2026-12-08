using System.Transactions;
using MediatR;

namespace Core.Application.Pipelines.Transaction;

/// <summary>
/// Birden fazla kaydı birlikte değiştiren istekler (ör. fatura + cari hareketi) bu arayüzle işaretlenir;
/// handler içindeki tüm kayıtlar tek transaction'da yapılır.
/// </summary>
public interface ITransactionalRequest;

/// <summary>
/// İşaretli istekleri ortam transaction'ı (<see cref="TransactionScope"/>) içinde çalıştırır.
/// Handler başarıyla biterse onaylanır; hata fırlarsa scope tamamlanmadan kapanır ve her şey geri alınır.
/// </summary>
public sealed class TransactionScopeBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : ITransactionalRequest
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        using var scope = new TransactionScope(
            TransactionScopeOption.Required,
            new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted },
            TransactionScopeAsyncFlowOption.Enabled);

        var response = await next(cancellationToken);
        scope.Complete();
        return response;
    }
}
