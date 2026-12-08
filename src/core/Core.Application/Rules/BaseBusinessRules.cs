using Core.CrossCuttingConcerns.Exceptions;

namespace Core.Application.Rules;

/// <summary>
/// Özelliklerin iş kuralı sınıflarının temeli (<c>Features/&lt;Özellik&gt;/Rules/&lt;Özellik&gt;BusinessRules</c>).
/// </summary>
public abstract class BaseBusinessRules
{
    /// <summary>Kayıt yoksa <see cref="NotFoundException"/> fırlatır; varsa null olmayan değeri döner.</summary>
    protected static T EnsureExists<T>(T? entity, string message)
        where T : class =>
        entity ?? throw new NotFoundException(message);
}
