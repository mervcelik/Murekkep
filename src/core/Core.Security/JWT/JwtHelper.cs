using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Core.Security.JWT;

/// <summary><see cref="ITokenHelper"/>'ın HS256 uygulaması. Her token'a benzersiz <c>jti</c> eklenir.</summary>
public sealed class JwtHelper : ITokenHelper
{
    private readonly TokenOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly SigningCredentials _credentials;
    private readonly JsonWebTokenHandler _handler = new() { SetDefaultTimesOnTokenCreation = false };

    public JwtHelper(TokenOptions options, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.EnsureValid();
        _options = options;
        _timeProvider = timeProvider;
        _credentials = new SigningCredentials(JwtValidation.CreateSecurityKey(options.SecurityKey), SecurityAlgorithms.HmacSha256);
    }

    public AccessToken CreateToken(IEnumerable<Claim> claims)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(_options.AccessTokenExpirationMinutes);

        var subject = new ClaimsIdentity(claims);
        subject.AddClaim(new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")));

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Subject = subject,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = _credentials,
        });

        return new AccessToken(token, expires);
    }
}
