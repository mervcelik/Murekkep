using Murekkep.Application.Features.Cariler.Models;

namespace Murekkep.Application.Features.Imports.CariExcel;

/// <summary>Excel'den okunan satır; <see cref="RowNo"/> Excel'deki satır numarasıdır.</summary>
public sealed record CariExcelRow(int RowNo, CariInputModel Values);

/// <summary><see cref="Code"/>: <c>INVALID</c> (alan kuralı), <c>DUPLICATE</c> (listede tekrar), <c>EXISTS</c> (kayıtlı cari).</summary>
public sealed record CariImportFieldError(string Field, string Code, string Message);

public static class CariImportErrorCodes
{
    public const string Invalid = "INVALID";
    public const string Duplicate = "DUPLICATE";
    public const string Exists = "EXISTS";
}

public sealed record CariImportRowDto(int RowNo, CariInputModel Values, IReadOnlyList<CariImportFieldError> Errors);

public sealed record CariExcelPreviewDto(
    Guid FileId,
    string FileName,
    int MaxRows,
    int ErrorRowCount,
    IReadOnlyList<CariImportRowDto> Rows);

public sealed record CariImportResultDto(int Created);
