using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Features.Exports.Models;
using Murekkep.Application.Features.Statements.Services;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Exports.Commands.StartStatementsZip;

/// <summary>
/// Seçilen yılın tüm cari ekstrelerini tek ZIP'te hazırlamayı başlatır (arka plan işi). Aynı yıl için bekleyen veya
/// çalışan iş varsa yenisi açılmaz, o döner.
/// </summary>
public sealed record StartStatementsZipCommand(int Year) : IRequest<ExportJobDto>
{
    internal sealed class Handler(
        IExportJobRepository jobs,
        IBackgroundJobs backgroundJobs,
        StatementService statements) : IRequestHandler<StartStatementsZipCommand, ExportJobDto>
    {
        public async Task<ExportJobDto> Handle(StartStatementsZipCommand request, CancellationToken cancellationToken)
        {
            var company = await statements.GetCompanyAsync(cancellationToken);
            var active = await jobs.Query()
                .Where(j => j.Kind == ExportJobKind.StatementsZip && j.Year == request.Year
                    && (j.Status == ExportJobStatus.Queued || j.Status == ExportJobStatus.Running))
                .OrderByDescending(j => j.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
            if (active is not null) return ExportJobDto.From(active, null);

            var job = await jobs.AddAsync(new ExportJob
            {
                Id = Guid.CreateVersion7(),
                Kind = ExportJobKind.StatementsZip,
                Year = request.Year,
                Status = ExportJobStatus.Queued,
            }, cancellationToken);

            // Kayıt işlendikten sonra kuyruğa alınır: iş başladığında kaydı mutlaka bulur.
            await backgroundJobs.EnqueueStatementsZipAsync(job.Id, company.Id, cancellationToken);
            var current = await jobs.Query().AsNoTracking().FirstAsync(j => j.Id == job.Id, cancellationToken);
            return ExportJobDto.From(current, null);
        }
    }
}

public sealed class StartStatementsZipCommandValidator : AbstractValidator<StartStatementsZipCommand>
{
    public StartStatementsZipCommandValidator(StatementService statements) =>
        RuleFor(x => x.Year)
            .InclusiveBetween(StatementService.MinYear, statements.MaxYear)
            .WithMessage($"Yıl {StatementService.MinYear} ile {statements.MaxYear} arasında olmalı.");
}
