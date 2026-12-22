namespace Murekkep.Application.Services.Abstractions;

/// <summary>İsteğin kaynağı (oturum kayıtları için). Kullanıcısız bağlamlarda değerler null'dır.</summary>
public interface IRequestInfo
{
    string? IpAddress { get; }
}
