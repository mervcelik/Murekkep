using Core.CrossCuttingConcerns.Exceptions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Features.Admin.Constants;
using Murekkep.Application.Features.Cariler.Constants;
using Murekkep.Application.Features.Invoices.Constants;

namespace Murekkep.Persistence.Contexts;

/// <summary>
/// Benzersizlik iş kurallarında kayıttan önce kontrol edilir; iki istek aynı anda gelirse ikisi de kontrolü geçer ve
/// ikincisini benzersiz indeks durdurur. O hata burada iş kuralıyla aynı <c>409</c> yanıtına çevrilir.
/// </summary>
internal static class UniqueViolations
{
    public const string GenericErrorCode = "CONCURRENT_CONFLICT";

    private static readonly (string Index, string Code, string Message)[] Known =
    [
        ("UX_Invoices_CompanyId_Direction_InvoiceNo", InvoiceErrors.InvoiceNoExists, "Bu numarayla kayıtlı bir fatura zaten var."),
        ("UX_Invoices_CompanyId_Ettn", InvoiceErrors.EttnExists, "Bu ETTN ile kayıtlı bir fatura zaten var."),
        ("UX_Cariler_CompanyId_TaxNumber", CariErrors.TaxNumberExists, "Bu vergi numarasıyla kayıtlı bir cari zaten var."),
        ("IX_Users_NormalizedEmail", AdminErrors.UserEmailExists, "Bu e-posta adresiyle kayıtlı bir kullanıcı zaten var."),
    ];

    public static ConflictException? TryTranslate(DbUpdateException exception)
    {
        // 2601: benzersiz indeks, 2627: benzersiz kısıt ihlali.
        if (exception.InnerException is not SqlException { Number: 2601 or 2627 } sql) return null;

        foreach (var (index, code, message) in Known)
            if (sql.Message.Contains($"'{index}'", StringComparison.Ordinal))
                return new ConflictException(code, message);

        return new ConflictException(GenericErrorCode, "Bu kayıt aynı anda başka bir işlemle değişti. Sayfayı yenileyip tekrar deneyin.");
    }
}
