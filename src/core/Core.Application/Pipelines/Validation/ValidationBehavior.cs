using FluentValidation;
using MediatR;
using ValidationException = Core.CrossCuttingConcerns.Exceptions.ValidationException;

namespace Core.Application.Pipelines.Validation;

/// <summary>
/// İsteğin tüm FluentValidation doğrulayıcılarını çalıştırır; hata varsa handler'a gitmeden
/// alan bazlı <see cref="ValidationException"/> fırlatır. Alan adları camelCase'e çevrilir
/// (JSON ile aynı: <c>Lines[0].Quantity</c> → <c>lines[0].quantity</c>).
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (!validators.Any())
            return await next(cancellationToken);

        var context = new ValidationContext<TRequest>(request);
        var results = await Task.WhenAll(validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        var errors = results
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .GroupBy(f => ToCamelCasePath(f.PropertyName), StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => g.Select(f => f.ErrorMessage).Distinct(StringComparer.Ordinal).ToArray(),
                StringComparer.Ordinal);

        if (errors.Count > 0)
            throw new ValidationException(errors);

        return await next(cancellationToken);
    }

    internal static string ToCamelCasePath(string propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
            return string.Empty;

        var segments = propertyName.Split('.');
        for (var i = 0; i < segments.Length; i++)
        {
            var segment = segments[i];
            if (segment.Length > 0 && char.IsUpper(segment[0]))
                segments[i] = char.ToLowerInvariant(segment[0]) + segment[1..];
        }

        return string.Join('.', segments);
    }
}
