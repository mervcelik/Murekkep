using Murekkep.Application.Features.Imports.CariExcel;

namespace Murekkep.Application.Services.Abstractions;

/// <summary>Cari aktarım Excel'i (Infrastructure, ClosedXML; K-014). Sütunlar: <see cref="CariExcelColumns"/>.</summary>
public interface ICariExcelFile
{
    /// <summary>Boş şablon: başlık satırı, metin biçimli hücreler ve açıklama sayfası.</summary>
    byte[] CreateTemplate();

    /// <summary>
    /// İlk sayfayı okur; boş satırlar atlanır. Bozuk dosya, eksik zorunlu başlık, boş liste veya
    /// <see cref="CariExcelColumns.MaxRows"/> üstü satır <c>BusinessException</c> ile reddedilir.
    /// </summary>
    IReadOnlyList<CariExcelRow> Read(Stream content);
}
