using FluentValidation;
using Murekkep.Application.Common;
using Murekkep.Application.Features.Companies.Models;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Companies.Rules;

/// <summary>Şirket bilgisi alanlarının ortak doğrulaması (şirket ekranı ve admin paneli).</summary>
public sealed class CompanyInfoValidator : AbstractValidator<ICompanyInfo>
{
    public CompanyInfoValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Ünvan boş olamaz.")
            .MaximumLength(Company.TitleMaxLength).WithMessage($"Ünvan en fazla {Company.TitleMaxLength} karakter olabilir.");
        RuleFor(x => x.TaxNumber).ValidTaxNumber();
        RuleFor(x => x.TaxOffice).MaximumLength(100).WithMessage("Vergi dairesi en fazla 100 karakter olabilir.");
        RuleFor(x => x.Address).MaximumLength(500).WithMessage("Adres en fazla 500 karakter olabilir.");
        RuleFor(x => x.City).MaximumLength(50).WithMessage("İl en fazla 50 karakter olabilir.");
        RuleFor(x => x.District).MaximumLength(50).WithMessage("İlçe en fazla 50 karakter olabilir.");
        RuleFor(x => x.Phone).MaximumLength(30).WithMessage("Telefon en fazla 30 karakter olabilir.");
        RuleFor(x => x.Email!).ValidEmail().When(x => !string.IsNullOrWhiteSpace(x.Email));
    }

    /// <summary>Boşlukları temizler; boş isteğe bağlı alanları null yapar.</summary>
    public static void Apply(ICompanyInfo source, Company target)
    {
        target.Title = source.Title.Trim();
        target.TaxNumber = source.TaxNumber.Trim();
        target.TaxOffice = Clean(source.TaxOffice);
        target.Address = Clean(source.Address);
        target.City = Clean(source.City);
        target.District = Clean(source.District);
        target.Phone = Clean(source.Phone);
        target.Email = Clean(source.Email);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
