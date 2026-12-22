namespace Murekkep.Application.Services.Abstractions;

/// <summary>Uygulamanın kendi SMTP hesabından giden sistem mailleri (K-025).</summary>
public interface ISystemMailSender
{
    /// <param name="resetToken">URL'e eklenecek ham token (özet değil).</param>
    Task SendPasswordResetAsync(string email, string fullName, string resetToken, CancellationToken cancellationToken = default);
}
