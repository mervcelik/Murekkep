namespace Murekkep.Domain.Enums;

/// <summary>SMTP bağlantı güvenliği.</summary>
public enum MailSecurity
{
    None = 0,

    /// <summary>Bağlanır bağlanmaz TLS (genelde 465).</summary>
    SslOnConnect = 1,

    /// <summary>Düz bağlanıp STARTTLS (genelde 587).</summary>
    StartTls = 2,
}

/// <summary>Şirket başına bir set şablon (01-PROJE-TANIMI.md §11): fatura, ekstre ve imza.</summary>
public enum MailTemplateKind
{
    Invoice = 1,
    Statement = 2,
    Signature = 3,
}

public enum MailKind
{
    Test = 1,
    Invoice = 2,
    Statement = 3,
}

public enum MailStatus
{
    /// <summary>Kuyrukta, gönderilmeyi bekliyor.</summary>
    Queued = 1,
    Sent = 2,

    /// <summary>Geçici hata; arka plan işi tekrar deneyecek.</summary>
    Retrying = 3,
    Failed = 4,
}
