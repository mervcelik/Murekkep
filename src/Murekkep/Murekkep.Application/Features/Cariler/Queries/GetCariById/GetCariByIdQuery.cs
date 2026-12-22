using AutoMapper;
using MediatR;
using Murekkep.Application.Features.Cariler.Models;
using Murekkep.Application.Features.Cariler.Rules;

namespace Murekkep.Application.Features.Cariler.Queries.GetCariById;

public sealed record GetCariByIdQuery(Guid Id) : IRequest<CariDto>
{
    internal sealed class Handler(CariBusinessRules rules, IMapper mapper) : IRequestHandler<GetCariByIdQuery, CariDto>
    {
        public async Task<CariDto> Handle(GetCariByIdQuery request, CancellationToken cancellationToken) =>
            mapper.Map<CariDto>(await rules.GetAsync(request.Id, tracking: false, cancellationToken));
    }
}
