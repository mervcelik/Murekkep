using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Core.Security.JWT;

/// <summary>Token doğrulama kuralları tek yerde: imza, issuer, audience, ömür zorunlu; sadece HS256 kabul edilir.</summary>
public static class JwtValidation
{
    public static SymmetricSecurityKey CreateSecurityKey(string key) => new(Encoding.UTF8.GetBytes(key));

    public static TokenValidationParameters CreateParameters(TokenOptions options, string nameClaimType, string roleClaimType)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.EnsureValid();

        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = options.Issuer,
            ValidateAudience = true,
            ValidAudience = options.Audience,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = CreateSecurityKey(options.SecurityKey),
            // alg=none ve başka algoritmalarla imzalanmış token'lar reddedilir.
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(options.ClockSkewSeconds),
            NameClaimType = nameClaimType,
            RoleClaimType = roleClaimType,
        };
    }
}
