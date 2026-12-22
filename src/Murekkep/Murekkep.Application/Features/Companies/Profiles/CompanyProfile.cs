using AutoMapper;
using Murekkep.Application.Features.Companies.Models;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Companies.Profiles;

public sealed class CompanyProfile : Profile
{
    public CompanyProfile() => CreateMap<Company, CompanyDto>()
        .ForCtorParam(nameof(CompanyDto.HasLogo), o => o.MapFrom(c => c.LogoFileId != null));
}
