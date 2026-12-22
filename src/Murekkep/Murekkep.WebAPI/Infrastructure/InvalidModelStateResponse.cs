using Core.CrossCuttingConcerns.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Murekkep.WebAPI.Infrastructure;

/// <summary>
/// Model bağlama hataları (ör. JSON biçimi bozuk, tarih okunamadı) da diğer doğrulama hatalarıyla
/// aynı biçimde döner: ProblemDetails + <c>errorCode = VALIDATION_FAILED</c> + <c>errors</c>.
/// </summary>
internal static class InvalidModelStateResponse
{
    public static IActionResult Create(ActionContext context)
    {
        // Form okunurken gövde/multipart boyut sınırı aşıldıysa bu bir alan hatası değil: 413.
        if (IsRequestTooLarge(context))
        {
            var tooLarge = ExceptionMiddleware.CreateProblem(context.HttpContext,
                new BadHttpRequestException("Request body too large.", StatusCodes.Status413PayloadTooLarge));
            return new ObjectResult(tooLarge)
            {
                StatusCode = tooLarge.Status,
                ContentTypes = { ExceptionMiddleware.ProblemContentType },
            };
        }

        var errors = context.ModelState
            .Where(e => e.Value is { Errors.Count: > 0 })
            .ToDictionary(
                e => ToCamelCase(e.Key),
                e => e.Value!.Errors
                    .Select(x => string.IsNullOrWhiteSpace(x.ErrorMessage) ? "Geçersiz değer." : x.ErrorMessage)
                    .ToArray());

        var problem = ExceptionMiddleware.CreateProblem(context.HttpContext, new ValidationException(errors));
        return new ObjectResult(problem)
        {
            StatusCode = problem.Status,
            ContentTypes = { ExceptionMiddleware.ProblemContentType },
        };
    }

    private static bool IsRequestTooLarge(ActionContext context) =>
        context.ModelState.Values
            .SelectMany(v => v.Errors)
            .Any(e => IsSizeLimitMessage(e.ErrorMessage) || Causes(e.Exception).Any(x =>
                x is BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge }
                || (x is InvalidDataException && IsSizeLimitMessage(x.Message))));

    // Form bağlayıcısı sınır hatasını istisnasız, sadece mesajla bildirir
    // ("Failed to read the request form. Multipart body length limit ... exceeded." / "Request body too large.").
    private static bool IsSizeLimitMessage(string? message) =>
        message is not null
        && (message.Contains("length limit", StringComparison.OrdinalIgnoreCase)
            || message.Contains("body too large", StringComparison.OrdinalIgnoreCase));

    private static IEnumerable<Exception> Causes(Exception? exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
            yield return current;
    }

    private static string ToCamelCase(string key) =>
        string.IsNullOrEmpty(key) || !char.IsUpper(key[0]) ? key.TrimStart('$', '.') : char.ToLowerInvariant(key[0]) + key[1..];
}

internal static class CorsPolicies
{
    public const string Web = "Web";
}
