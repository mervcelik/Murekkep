using Murekkep.Application.Features.Statements.Models;

namespace Murekkep.Application.Services.Abstractions;

/// <summary>Cari ekstresini PDF'e çevirir (Infrastructure: QuestPDF). Veri modeli PDF'ten bağımsız hesaplanır ve test edilir.</summary>
public interface IStatementPdfRenderer
{
    /// <param name="logo">Şirket logosu (PNG/JPG, K-068); yoksa başlıkta sadece şirket bilgileri.</param>
    /// <param name="generatedAt">Belgenin üretildiği an, Europe/Istanbul yerel saati.</param>
    byte[] Render(StatementDto statement, byte[]? logo, DateTime generatedAt);
}
