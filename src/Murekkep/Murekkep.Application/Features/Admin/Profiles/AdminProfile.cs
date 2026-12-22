using AutoMapper;
using Murekkep.Application.Features.Admin.Models;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Admin.Profiles;

public sealed class AdminProfile : Profile
{
    public AdminProfile()
    {
        CreateMap<User, AdminUserDto>();
        CreateMap<Company, AdminCompanyDto>().ForCtorParam(nameof(AdminCompanyDto.UserCount), o => o.MapFrom(_ => 0));
    }
}
