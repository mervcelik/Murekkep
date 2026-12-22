using Murekkep.Application.Features.Cariler.Models;
using Murekkep.Application.Features.CariTransactions.Models;
using Murekkep.Application.Features.Invoices.Models;
using Murekkep.Domain.Enums;

namespace Murekkep.WebAPI.Contracts;

// İstek gövdeleri. Kimlik (id) ve şirket (CompanyId) gövdeden değil, rotadan veya token'dan gelir.

/// <summary><c>rememberMe</c>: "Beni hatırla" (K-063); verilmezse işaretsiz sayılır. Mobilde oturum her zaman kalıcıdır.</summary>
public sealed record LoginRequest(string Email, string Password, bool RememberMe = false);

/// <summary>Web istemcisinde boş gönderilir (token cookie'de); mobilde dolu.</summary>
public sealed record RefreshRequest(string? RefreshToken);

/// <summary><c>refreshToken</c>: mobilde mevcut oturumun token'ı (web'de cookie'den okunur).</summary>
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword, string? RefreshToken = null);

public sealed record ForgotPasswordRequest(string Email);

public sealed record ResetPasswordRequest(string Token, string NewPassword);

public sealed record CompanyInfoRequest(
    string Title,
    string TaxNumber,
    string? TaxOffice,
    string? Address,
    string? City,
    string? District,
    string? Phone,
    string? Email);

public sealed record CreateCompanyUserRequest(string FullName, string Email, string TemporaryPassword);

public sealed record ResetUserPasswordRequest(string TemporaryPassword);

public sealed record CariRequest(
    string Title,
    string TaxNumber,
    string? TaxOffice,
    string? Email,
    string? Phone,
    string? Address,
    string? City,
    string? District,
    string? ContactPerson,
    string? Note);

/// <summary>
/// Fatura oluştur/güncelle gövdesi. Toplam alanları yoktur; istemci gönderse de yok sayılır, sunucu hesaplar.
/// </summary>
public sealed record InvoiceRequest(
    Guid CariId,
    InvoiceDirection Direction,
    InvoiceKind Kind,
    string InvoiceNo,
    Guid? Ettn,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    int? WithholdingTenths,
    IReadOnlyList<InvoiceLineInputModel> Lines,
    InvoiceSource? Source = null,
    CariInputModel? NewCari = null);

public sealed record InvoiceNoteRequest(string Text);

/// <summary>Elle girilen cari hareket (tahsilat, ödeme, çek, senet, borç/alacak dekontu).</summary>
public sealed record CariTransactionRequest(
    Guid CariId,
    TransactionType Type,
    DateOnly Date,
    DateOnly? DueDate,
    string? DocumentNo,
    string? Description,
    decimal Amount,
    PaymentMethod? PaymentMethod,
    InstrumentInputModel? Instrument);

/// <summary>"Devir yap" / "Yeniden hesapla". <c>overwriteManual</c>: farklı çıkan elle devirlerin üzerine yaz (kullanıcı onayı).</summary>
public sealed record RunCarryOverRequest(bool OverwriteManual = false);

/// <summary>Önceki yıl verisi olmayan cari için elle devir (açılış bakiyesi).</summary>
public sealed record ManualCarryOverRequest(Guid CariId, int Year, decimal Amount, DebitCredit DebitCredit);

/// <summary>Toplu ekstre ZIP'i (K-069).</summary>
public sealed record StatementsZipRequest(int Year);

/// <summary>Excel aktarımında onaylanan cari satırları (K-076).</summary>
public sealed record CommitCariImportRequest(IReadOnlyList<CariInputModel>? Rows);

/// <summary>SMTP ayarları. <c>Password</c> boşsa kayıtlı şifre korunur.</summary>
public sealed record MailSettingsRequest(
    string Host,
    int Port,
    MailSecurity Security,
    string? Username,
    string? Password,
    string? FromName,
    string FromAddress,
    bool BccSelfByDefault = false);

/// <summary>Formdaki ayarlarla (kaydetmeden) test maili; <c>To</c> alıcı.</summary>
public sealed record MailTestRequest(
    string Host,
    int Port,
    MailSecurity Security,
    string? Username,
    string? Password,
    string? FromName,
    string FromAddress,
    string To);

public sealed record MailTemplateRequest(string? Subject, string Body);

public sealed record SendMailRequest(IReadOnlyList<string>? To, string Subject, string Body, bool BccSelf = false);

public sealed record SendStatementMailRequest(int Year, IReadOnlyList<string>? To, string Subject, string Body, bool BccSelf = false);
