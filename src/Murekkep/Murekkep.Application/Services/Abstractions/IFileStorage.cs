namespace Murekkep.Application.Services.Abstractions;

/// <summary>
/// Dosya deposu (02-MIMARI.md §8). Yollar depo köküne göre görelidir ve sadece uygulamanın ürettiği
/// <c>{companyId}/{yıl}/{tür}/{guid}.{uzantı}</c> biçimindedir; kullanıcıdan gelen ad yola girmez.
/// v1: sunucu diski (LocalFileStorage); ileride aynı arayüzle bulut depolama.
/// </summary>
public interface IFileStorage
{
    Task SaveAsync(string path, Stream content, CancellationToken cancellationToken = default);
    Task<Stream> OpenReadAsync(string path, CancellationToken cancellationToken = default);
    Task DeleteAsync(string path, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default);
}
