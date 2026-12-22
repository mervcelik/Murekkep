using System.Transactions;
using Core.CrossCuttingConcerns.Exceptions;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Persistence.Contexts;

namespace Murekkep.Persistence.Repositories;

/// <summary>SQL Server uygulama kilidi (<c>sp_getapplock</c>, transaction sahipli). 30 sn içinde alınamazsa hata.</summary>
public sealed class CarryOverLock(AppDbContext context) : ICarryOverLock
{
    public const int TimeoutMs = 30_000;
    public const string InProgressErrorCode = "CARRY_OVER_IN_PROGRESS";

    public async Task AcquireAsync(Guid companyId, CancellationToken cancellationToken)
    {
        if (Transaction.Current is null && context.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Devir kilidi bir transaction içinde alınmalıdır (ITransactionalRequest).");

        var resource = $"murekkep:carryover:{companyId:N}";
        var result = await context.Database
            .SqlQuery<int>($"""
                DECLARE @result int;
                EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = {TimeoutMs};
                SELECT @result AS [Value];
                """)
            .ToListAsync(cancellationToken);

        if (result.Count == 0 || result[0] < 0)
            throw new ConflictException(InProgressErrorCode, "Devir işlemi şu anda başka bir istek tarafından yapılıyor; biraz sonra tekrar deneyin.");
    }
}
