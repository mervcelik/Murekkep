namespace Murekkep.Domain.Enums;

/// <summary>Sabit roller (K-032). İzin matrisi yoktur.</summary>
public enum Role
{
    /// <summary>Bir şirkete bağlı kullanıcı; şirket içinde herkes eşit yetkilidir.</summary>
    CompanyUser = 1,

    /// <summary>Uygulamanın sahibi; sadece admin paneli. Hiçbir şirketin üyesi değildir.</summary>
    SystemAdmin = 2,
}
