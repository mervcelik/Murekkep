namespace Murekkep.Application.Services.Abstractions;

/// <summary>
/// Aynı şirkette aynı anda tek devir işlemi (02-MIMARI.md §7). Kilit açık transaction'a bağlıdır ve transaction
/// bitince bırakılır; çağıran istek <c>ITransactionalRequest</c> olmalıdır.
/// </summary>
public interface ICarryOverLock
{
    Task AcquireAsync(Guid companyId, CancellationToken cancellationToken);
}
