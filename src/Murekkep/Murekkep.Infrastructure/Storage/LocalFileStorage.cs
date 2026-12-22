using Microsoft.Extensions.Options;
using Murekkep.Application.Services.Abstractions;

namespace Murekkep.Infrastructure.Storage;

public sealed class FileStorageOptions
{
    public const string SectionName = "FileStorage";

    /// <summary>Depo kök klasörü (mutlak veya içerik köküne göre göreli). Yedeklenmesi gereken klasör budur.</summary>
    public string RootPath { get; set; } = "storage";
}

/// <summary>Sunucu diskinde dosya deposu. Kök dışına çıkan (path traversal) yollar reddedilir.</summary>
public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IOptions<FileStorageOptions> options)
    {
        _root = Path.GetFullPath(options.Value.RootPath);
        Directory.CreateDirectory(_root);
    }

    public async Task SaveAsync(string path, Stream content, CancellationToken cancellationToken = default)
    {
        var fullPath = Resolve(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        // Önce geçici dosyaya yaz, sonra taşı: yarım kalan yükleme geçerli dosya gibi görünmesin.
        var tempPath = fullPath + ".tmp";
        await using (var file = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            await content.CopyToAsync(file, cancellationToken);
        File.Move(tempPath, fullPath, overwrite: true);
    }

    public Task<Stream> OpenReadAsync(string path, CancellationToken cancellationToken = default)
    {
        var fullPath = Resolve(path);
        if (!File.Exists(fullPath)) throw new FileNotFoundException("Dosya bulunamadı.", path);
        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string path, CancellationToken cancellationToken = default)
    {
        var fullPath = Resolve(path);
        if (File.Exists(fullPath)) File.Delete(fullPath);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default) =>
        Task.FromResult(File.Exists(Resolve(path)));

    private string Resolve(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath))
            throw new ArgumentException("Geçersiz dosya yolu.", nameof(relativePath));

        var fullPath = Path.GetFullPath(Path.Combine(_root, relativePath));
        if (!fullPath.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new ArgumentException("Geçersiz dosya yolu.", nameof(relativePath));
        return fullPath;
    }
}
