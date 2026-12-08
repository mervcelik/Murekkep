namespace Murekkep.Domain.Common;

/// <summary>
/// Bir şirkete (kiracıya) ait kayıt. <see cref="CompanyId"/> asla istekten alınmaz; kaydetme sırasında
/// token'daki <c>cid</c> claim'inden atanır ve sorgular global filtreyle şirkete göre süzülür.
/// </summary>
public interface ITenantEntity
{
    Guid CompanyId { get; set; }
}
