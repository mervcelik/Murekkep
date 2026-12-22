using Core.CrossCuttingConcerns.Exceptions;

namespace Murekkep.Application.Features.Imports;

/// <summary>Yüklenen dosyayı belleğe sınırlı okur. Bildirilen uzunluğa güvenilmez; sınır aşılınca akış kesilir.</summary>
internal static class ImportFiles
{
    public const int PayloadTooLargeStatus = 413;

    public static async Task<MemoryStream> ReadWithLimitAsync(
        Stream source, long declaredLength, long limit, string errorCode, string message, CancellationToken cancellationToken)
    {
        if (declaredLength > limit) throw new BusinessException(errorCode, message, PayloadTooLargeStatus);

        var buffer = new MemoryStream();
        var chunk = new byte[81920];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(chunk, cancellationToken)) > 0)
        {
            total += read;
            if (total > limit) throw new BusinessException(errorCode, message, PayloadTooLargeStatus);
            await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
        }

        buffer.Position = 0;
        return buffer;
    }
}
