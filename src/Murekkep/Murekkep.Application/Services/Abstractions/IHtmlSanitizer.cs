namespace Murekkep.Application.Services.Abstractions;

/// <summary>Kullanıcının yazdığı mail HTML'inden izin verilmeyen etiket/özellikleri atar (Infrastructure: HtmlSanitizer).</summary>
public interface IHtmlSanitizer
{
    string Sanitize(string html);
}
