using AutoMapper;
using Murekkep.Application.Features.Cariler.Models;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Cariler.Profiles;

public sealed class CariProfile : Profile
{
    public CariProfile() => CreateMap<Cari, CariDto>();
}
