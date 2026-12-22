using System.Security.Claims;

namespace Core.Security.JWT;

/// <summary>İmzalı (HS256) erişim token'ı üretir. Hangi claim'lerin konacağına uygulama karar verir.</summary>
public interface ITokenHelper
{
    AccessToken CreateToken(IEnumerable<Claim> claims);
}
