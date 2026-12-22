namespace Murekkep.Application.Features.Auth.Constants;

/// <summary>Kimlik doğrulama hata kodları (istemci bunlara göre davranır).</summary>
public static class AuthErrors
{
    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    public const string UserInactive = "USER_INACTIVE";
    public const string CompanyInactive = "COMPANY_INACTIVE";
    public const string InvalidRefreshToken = "INVALID_REFRESH_TOKEN";
    public const string RefreshTokenReused = "REFRESH_TOKEN_REUSED";
    public const string InvalidResetToken = "INVALID_RESET_TOKEN";
    public const string SessionInvalid = "SESSION_INVALID";
    public const string PasswordChangeRequired = "PASSWORD_CHANGE_REQUIRED";
}
