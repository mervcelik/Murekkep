using Microsoft.AspNetCore.DataProtection;
using Murekkep.Application.Services.Abstractions;

namespace Murekkep.Infrastructure.Security;

/// <summary>
/// ASP.NET Core Data Protection ile sır şifreleme (02-MIMARI.md §10). Anahtarlar dosya deposunun altında kalıcı
/// klasörde tutulur; kaybolursa kayıtlı SMTP şifreleri çözülemez ve yeniden girilmelidir.
/// </summary>
public sealed class DataProtectionSecretProtector(IDataProtectionProvider provider) : ISecretProtector
{
    private const string Purpose = "Murekkep.MailSettings.Password.v1";

    private readonly IDataProtector _protector = provider.CreateProtector(Purpose);

    public string Protect(string plaintext) => _protector.Protect(plaintext);

    public string Unprotect(string protectedText) => _protector.Unprotect(protectedText);
}

/// <summary>Data Protection anahtar klasörü: <c>DataProtection__KeysPath</c>; boşsa dosya deposu kökü altında <c>_keys</c>.</summary>
public sealed class DataProtectionKeyOptions
{
    public const string SectionName = "DataProtection";

    public string? KeysPath { get; set; }
}
