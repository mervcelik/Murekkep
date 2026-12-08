using System.Text.Json;
using Core.CrossCuttingConcerns.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Core.UnitTests.CrossCuttingConcerns;

public sealed class ExceptionMiddlewareTests
{
    private static async Task<(int Status, string ContentType, JsonElement Body)> InvokeAsync(Exception exception)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider(),
        };
        context.Request.Path = "/api/v1/cariler";
        context.TraceIdentifier = "trace-123";
        context.Response.Body = new MemoryStream();

        var middleware = new ExceptionMiddleware(_ => throw exception, NullLogger<ExceptionMiddleware>.Instance);
        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        var body = await JsonSerializer.DeserializeAsync<JsonElement>(context.Response.Body, cancellationToken: TestContext.Current.CancellationToken);
        return (context.Response.StatusCode, context.Response.ContentType ?? string.Empty, body);
    }

    [Fact]
    public async Task ValidationException_400_ve_alan_hatalarini_doner()
    {
        var errors = new Dictionary<string, string[]> { ["taxNumber"] = ["Geçersiz vergi numarası."] };

        var (status, contentType, body) = await InvokeAsync(new ValidationException(errors));

        status.Should().Be(400);
        contentType.Should().StartWith("application/problem+json");
        body.GetProperty("status").GetInt32().Should().Be(400);
        body.GetProperty("title").GetString().Should().Be("Doğrulama hatası");
        body.GetProperty("errorCode").GetString().Should().Be("VALIDATION_FAILED");
        body.GetProperty("errors").GetProperty("taxNumber")[0].GetString().Should().Be("Geçersiz vergi numarası.");
        body.GetProperty("instance").GetString().Should().Be("/api/v1/cariler");
        body.GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
    }

    [Theory]
    [InlineData(typeof(ConflictException), 409, "CARI_TAX_NUMBER_EXISTS")]
    [InlineData(typeof(NotFoundException), 404, "NOT_FOUND")]
    [InlineData(typeof(AuthorizationException), 403, "FORBIDDEN")]
    public async Task Uygulama_hatalari_durum_kodu_ve_errorCode_ile_doner(Type type, int expectedStatus, string expectedCode)
    {
        AppException exception = type.Name switch
        {
            nameof(ConflictException) => new ConflictException(expectedCode, "Bu vergi numarasıyla bir cari zaten var."),
            nameof(NotFoundException) => new NotFoundException("Cari bulunamadı."),
            _ => new AuthorizationException("Bu işlem için yetkiniz yok."),
        };

        var (status, _, body) = await InvokeAsync(exception);

        status.Should().Be(expectedStatus);
        body.GetProperty("errorCode").GetString().Should().Be(expectedCode);
        body.GetProperty("detail").GetString().Should().Be(exception.Message);
        body.TryGetProperty("errors", out _).Should().BeFalse();
    }

    [Fact]
    public async Task BusinessException_verilen_durum_kodunu_kullanir()
    {
        var (status, _, body) = await InvokeAsync(
            new BusinessException("OFFICIAL_PDF_REQUIRED", "Önce resmi PDF'i yükleyin.", StatusCodes.Status422UnprocessableEntity));

        status.Should().Be(422);
        body.GetProperty("errorCode").GetString().Should().Be("OFFICIAL_PDF_REQUIRED");
    }

    [Fact]
    public async Task Beklenmeyen_hata_500_doner_ve_ic_ayrintiyi_sizdirmaz()
    {
        var (status, _, body) = await InvokeAsync(new InvalidOperationException("Connection string: Password=gizli"));

        status.Should().Be(500);
        body.GetProperty("errorCode").GetString().Should().Be("INTERNAL_ERROR");
        body.GetRawText().Should().NotContain("gizli").And.NotContain("InvalidOperationException");
    }

    [Fact]
    public async Task Hata_yoksa_yanitlara_dokunmaz()
    {
        var context = new DefaultHttpContext();
        var middleware = new ExceptionMiddleware(ctx =>
        {
            ctx.Response.StatusCode = 204;
            return Task.CompletedTask;
        }, NullLogger<ExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(204);
    }
}
