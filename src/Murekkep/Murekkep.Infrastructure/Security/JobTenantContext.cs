namespace Murekkep.Infrastructure.Security;

/// <summary>
/// Arka plan işinin kiracısı (iş başına DI kapsamı). Doluysa <see cref="CurrentUser.CompanyId"/> bunu döner; HTTP
/// isteğinde boştur ve kiracı token'dan gelir.
/// </summary>
public sealed class JobTenantContext
{
    public Guid? CompanyId { get; set; }
}
