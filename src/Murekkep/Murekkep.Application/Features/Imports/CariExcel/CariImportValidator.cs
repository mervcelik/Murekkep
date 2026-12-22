using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Features.Cariler.Models;
using Murekkep.Application.Features.Cariler.Rules;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Imports.CariExcel;

/// <summary>
/// Aktarılacak cari listesini satır satır doğrular: alan kuralları (cari formuyla aynı), dosya içinde tekrar eden
/// vergi numarası ve veritabanında zaten olan cari (K-055). Önizleme ve kayıt aynı kuralları kullanır.
/// </summary>
public sealed class CariImportValidator(ICariRepository cariler)
{
    private static readonly CariInfoValidator FieldValidator = new();

    public async Task<IReadOnlyList<IReadOnlyList<CariImportFieldError>>> ValidateAsync(
        IReadOnlyList<CariInputModel> rows, CancellationToken cancellationToken)
    {
        var errors = rows.Select(r => FieldValidator.Validate(r).Errors
                .Select(e => new CariImportFieldError(ToCamel(e.PropertyName), CariImportErrorCodes.Invalid, e.ErrorMessage))
                .ToList())
            .ToList();

        var taxNumbers = rows.Select(r => (r.TaxNumber ?? string.Empty).Trim()).ToList();

        // Dosya içinde tekrar: aynı numara geçen her satır işaretlenir.
        foreach (var group in taxNumbers.Select((t, i) => (t, i)).Where(x => x.t.Length > 0).GroupBy(x => x.t).Where(g => g.Count() > 1))
        {
            var positions = group.Select(x => x.i).ToList();
            foreach (var i in positions)
                errors[i].Add(new("taxNumber", CariImportErrorCodes.Duplicate, "Bu vergi numarası listede birden fazla kez geçiyor."));
        }

        var distinct = taxNumbers.Where(t => t.Length > 0).Distinct().ToList();
        var existing = distinct.Count == 0
            ? new Dictionary<string, string>()
            : await cariler.Query().AsNoTracking()
                .Where(c => distinct.Contains(c.TaxNumber))
                .Select(c => new { c.TaxNumber, c.Title })
                .ToDictionaryAsync(c => c.TaxNumber, c => c.Title, cancellationToken);

        for (var i = 0; i < rows.Count; i++)
            if (existing.TryGetValue(taxNumbers[i], out var title))
                errors[i].Add(new("taxNumber", CariImportErrorCodes.Exists, $"Bu vergi numarasıyla kayıtlı bir cari zaten var: {title}."));

        return errors;
    }

    private static string ToCamel(string name) => name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name[1..];
}
