using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Features.Statements.Services;

namespace Murekkep.Application.Features.Statements.Queries.GetCariStatementPdf;

/// <summary>
/// Carinin yıllık ekstresi PDF olarak (01-PROJE-TANIMI.md §8). İstek anında üretilir ve depoya yazılmaz; her istekte
/// güncel hareketlerden yeniden üretilir.
/// </summary>
public sealed record GetCariStatementPdfQuery(Guid CariId, int Year) : IRequest<FileContent>
{
    internal sealed class Handler(StatementService statements) : IRequestHandler<GetCariStatementPdfQuery, FileContent>
    {
        public async Task<FileContent> Handle(GetCariStatementPdfQuery request, CancellationToken cancellationToken)
        {
            var company = await statements.GetCompanyAsync(cancellationToken);
            var statement = await statements.BuildAsync(company, request.CariId, request.Year, cancellationToken);
            var logo = await statements.LoadLogoAsync(company, cancellationToken);
            var pdf = statements.RenderPdf(statement, logo);
            return new FileContent(new MemoryStream(pdf), StatementBuilder.FileStem(statement.Cari.Title, request.Year) + ".pdf",
                StatementService.PdfContentType);
        }
    }
}

public sealed class GetCariStatementPdfQueryValidator : AbstractValidator<GetCariStatementPdfQuery>
{
    public GetCariStatementPdfQueryValidator(StatementService statements) =>
        RuleFor(x => x.Year)
            .InclusiveBetween(StatementService.MinYear, statements.MaxYear)
            .WithMessage($"Yıl {StatementService.MinYear} ile {statements.MaxYear} arasında olmalı.");
}
