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

    private static string ToCamelCase(string key) =>
        string.IsNullOrEmpty(key) || !char.IsUpper(key[0]) ? key.TrimStart('$', '.') : char.ToLowerInvariant(key[0]) + key[1..];
}

internal static class CorsPolicies
{
    public const string Web = "Web";
}
