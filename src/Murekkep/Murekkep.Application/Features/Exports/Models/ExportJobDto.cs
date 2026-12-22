using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Exports.Models;

/// <summary>Dışa aktarma işinin durumu. Hazır olunca <c>FileId</c> ile <c>GET /files/{id}</c>'den indirilir.</summary>
public sealed record ExportJobDto(
    Guid Id,
    ExportJobKind Kind,
    int Year,
    ExportJobStatus Status,
    int Processed,
    int Total,
    Guid? FileId,
    string? FileName,
    string? Error,
    DateTime CreatedAt,
    DateTime? CompletedAt)
{
    public static ExportJobDto From(ExportJob job, string? fileName) => new(
        job.Id, job.Kind, job.Year, job.Status, job.Processed, job.Total, job.FileId, fileName, job.Error, job.CreatedAt, job.CompletedAt);
}
