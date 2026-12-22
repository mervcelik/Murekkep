using AutoMapper;
using Core.Security.Hashing;
using FluentValidation;
using MediatR;
using Murekkep.Application.Common;
using Murekkep.Application.Features.Admin.Models;
using Murekkep.Application.Features.Admin.Rules;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Admin.Commands.CreateCompanyUser;

/// <summary>Şirkete kullanıcı ekler. Geçici şifre ilk girişte değiştirilmek zorundadır (K-051).</summary>
public sealed record CreateCompanyUserCommand(Guid CompanyId, string FullName, string Email, string TemporaryPassword)
    : IRequest<AdminUserDto>
{
    public override string ToString() => $"CreateCompanyUserCommand {{ CompanyId = {CompanyId}, Email = {Email} }}";

    internal sealed class Handler(IUserRepository users, IPasswordHasher passwordHasher, AdminBusinessRules rules, IMapper mapper)
        : IRequestHandler<CreateCompanyUserCommand, AdminUserDto>
    {
        public async Task<AdminUserDto> Handle(CreateCompanyUserCommand request, CancellationToken cancellationToken)
        {
            var company = await rules.GetCompanyAsync(request.CompanyId, tracking: false, cancellationToken);
            AdminBusinessRules.EnsureCompanyActive(company);
            await rules.EnsureEmailUniqueAsync(request.Email, cancellationToken);

            var user = User.CreateCompanyUser(company.Id, request.FullName, request.Email, passwordHasher.Hash(request.TemporaryPassword));
            await users.AddAsync(user, cancellationToken);
            return mapper.Map<AdminUserDto>(user);
        }
    }
}

public sealed class CreateCompanyUserCommandValidator : AbstractValidator<CreateCompanyUserCommand>
{
    public CreateCompanyUserCommandValidator()
    {
        RuleFor(x => x.CompanyId).NotEmpty();
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Ad soyad boş olamaz.")
            .MaximumLength(150).WithMessage("Ad soyad en fazla 150 karakter olabilir.");
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.TemporaryPassword).StrongPassword();
    }
}
