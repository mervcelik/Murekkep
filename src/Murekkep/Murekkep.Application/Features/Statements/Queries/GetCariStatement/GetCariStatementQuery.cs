using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Features.Statements.Services;

namespace Murekkep.Application.Features.Statements.Queries.GetCariStatement;

/// <summary>Carinin yıllık ekstresi (ekranda ve mobilde gösterim için JSON).</summary>
public sealed record GetCariStatementQuery(Guid CariId, int Year) : IRequest<StatementDto>
{
    internal sealed class Handler(StatementService statements) : IRequestHandler<GetCariStatementQuery, StatementDto>
    {
        public async Task<StatementDto> Handle(GetCariStatementQuery request, CancellationToken cancellationToken)
        {
            var company = await statements.GetCompanyAsync(cancellationToken);
            return await statements.BuildAsync(company, request.CariId, request.Year, cancellationToken);
        }
    }
}

public sealed class GetCariStatementQueryValidator : AbstractValidator<GetCariStatementQuery>
{
    public GetCariStatementQueryValidator(StatementService statements) =>
        RuleFor(x => x.Year)
            .InclusiveBetween(StatementService.MinYear, statements.MaxYear)
            .WithMessage($"Yıl {StatementService.MinYear} ile {statements.MaxYear} arasında olmalı.");
}
