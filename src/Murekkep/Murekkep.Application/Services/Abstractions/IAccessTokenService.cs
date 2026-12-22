using Core.Security.JWT;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Services.Abstractions;

/// <summary>Kullanıcı için erişim token'ı (JWT) üretir: <c>sub</c>, <c>cid</c>, <c>role</c>, <c>sstamp</c>, <c>jti</c>.</summary>
public interface IAccessTokenService
{
    AccessToken Create(User user);
}
