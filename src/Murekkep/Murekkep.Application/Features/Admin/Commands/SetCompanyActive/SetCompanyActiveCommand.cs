using MediatR;
using Murekkep.Application.Features.Admin.Rules;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Admin.Commands.SetCompanyActive;

/// <summary>
/// Şirketi pasifleştirir/aktifleştirir. Pasif şirketin kullanıcıları giriş yapamaz; açık oturumları
/// bir sonraki istekte düşer (oturum doğrulayıcı şirketin aktifliğine bakar).
/// </summary>
public sealed record SetCompanyActiveCommand(Guid Id, bool IsActive) : IRequest
{
    internal sealed class Handler(ICompanyRepository companies, AdminBusinessRules rules, ISessionValidator sessionValidator)
        : IRequestHandler<SetCompanyActiveCommand>
    {
        public async Task Handle(SetCompanyActiveCommand request, CancellationToken cancellationToken)
        {
            var company = await rules.GetCompanyAsync(request.Id, tracking: true, cancellationToken);
            if (company.IsActive == request.IsActive) return;

            company.IsActive = request.IsActive;
            await companies.UpdateAsync(company, cancellationToken);
            sessionValidator.InvalidateCompany(company.Id);
        }
    }
}
