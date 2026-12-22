using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Core.CrossCuttingConcerns.Exceptions;

/// <summary>
/// Yakalanmamış hataları RFC 7807 <see cref="ProblemDetails"/> yanıtına çevirir.
/// Her yanıtta makine okunur <c>errorCode</c> ve <c>traceId</c>; doğrulama hatalarında <c>errors</c> bulunur.
/// Beklenmeyen hataların ayrıntısı istemciye gönderilmez, sadece loglanır.
/// </summary>
public sealed class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public const string InternalErrorCode = "INTERNAL_ERROR";
    public const string PayloadTooLargeErrorCode = "PAYLOAD_TOO_LARGE";
    public const string BadRequestErrorCode = "BAD_REQUEST";
    public const string ProblemContentType = "application/problem+json";

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
            {
                // İstemci bağlantıyı kapattı; yanıt yazmanın anlamı yok.
                return;
            }

            await WriteProblemAsync(context, exception);
        }
    }

    private async Task WriteProblemAsync(HttpContext context, Exception exception)
    {
        var problem = CreateProblem(context, exception);

        if (problem.Status >= StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Beklenmeyen hata: {Method} {Path}", context.Request.Method, context.Request.Path);
        else
            logger.LogInformation("İstek {Status} ile sonuçlandı ({ErrorCode}): {Message}",
                problem.Status, problem.Extensions["errorCode"], exception.Message);

        context.Response.Clear();
        context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(problem, options: null, contentType: ProblemContentType);
    }

    public static ProblemDetails CreateProblem(HttpContext context, Exception exception)
    {
        ProblemDetails problem;
        string errorCode;

        switch (exception)
        {
            case ValidationException validation:
                problem = new ProblemDetails
                {
                    Status = validation.StatusCode,
                    Title = validation.Title,
                    Detail = validation.Message,
                };
                problem.Extensions["errors"] = validation.Errors;
                errorCode = validation.ErrorCode;
                break;

            case AppException app:
                problem = new ProblemDetails
                {
                    Status = app.StatusCode,
                    Title = app.Title,
                    Detail = app.Message,
                };
                errorCode = app.ErrorCode;
                break;

            // Kestrel/form okuma hataları (ör. istek gövdesi sınırı aşıldı → 413).
            case BadHttpRequestException badRequest:
                problem = new ProblemDetails
                {
                    Status = badRequest.StatusCode,
                    Title = badRequest.StatusCode == StatusCodes.Status413PayloadTooLarge ? "İstek çok büyük" : "Geçersiz istek",
                    Detail = badRequest.StatusCode == StatusCodes.Status413PayloadTooLarge
                        ? "Gönderilen dosya veya veri izin verilen boyutu aşıyor."
                        : "İstek okunamadı.",
                };
                errorCode = badRequest.StatusCode == StatusCodes.Status413PayloadTooLarge ? PayloadTooLargeErrorCode : BadRequestErrorCode;
                break;

            default:
                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "Sunucu hatası",
                    Detail = "Beklenmeyen bir hata oluştu. Lütfen daha sonra tekrar deneyin.",
                };
                errorCode = InternalErrorCode;
                break;
        }

        problem.Type = $"https://httpstatuses.io/{problem.Status}";
        problem.Instance = context.Request.Path;
        problem.Extensions["errorCode"] = errorCode;
        problem.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;
        return problem;
    }
}

public static class ExceptionMiddlewareExtensions
{
    /// <summary>Hata middleware'ini ekler. Pipeline'ın en başında çağrılmalıdır.</summary>
    public static IApplicationBuilder UseExceptionMiddleware(this IApplicationBuilder app) =>
        app.UseMiddleware<ExceptionMiddleware>();
}
