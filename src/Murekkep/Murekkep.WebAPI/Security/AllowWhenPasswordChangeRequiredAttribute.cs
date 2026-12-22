namespace Murekkep.WebAPI.Security;

/// <summary>
/// Geçici şifreyle giriş yapmış (şifresini henüz değiştirmemiş) kullanıcının da erişebileceği uç noktalar:
/// me, şifre değiştir, çıkış (K-051). Diğer tüm uçlar <c>403 PASSWORD_CHANGE_REQUIRED</c> döner.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AllowWhenPasswordChangeRequiredAttribute : Attribute;
