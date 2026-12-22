using Core.CrossCuttingConcerns.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Features.Exports.Constants;
using Murekkep.Application.Features.Exports.Models;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Exports.Queries.GetExportJob;

/// <summary>Dışa aktarma durumu (istemci birkaç saniyede bir sorar). Başka şirketin işi 404.</summary>
public sealed record GetExportJobQuery(Guid Id) : IRequest<ExportJobDto>
{
    internal sealed class Handler(IExportJobRepository jobs, IStoredFileRepository files)
        : IRequestHandler<GetExportJobQuery, ExportJobDto>
    {
        public async Task<ExportJobDto> Handle(GetExportJobQuery request, CancellationToken cancellationToken)
        {
            var job = await jobs.Query().AsNoTracking().FirstOrDefaultAsync(j => j.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException(ExportErrors.NotFoundMessage);
            string? fileName = null;
            if (job.FileId is { } fileId)
                fileName = await files.Query().Where(f => f.Id == fileId).Select(f => f.FileName).FirstOrDefaultAsync(cancellationToken);
            return ExportJobDto.From(job, fileName);
        }
    }
}
