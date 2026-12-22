using FluentValidation;
using Murekkep.Application.Common;
using Murekkep.Application.Features.Cariler.Models;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Cariler.Rules;

/// <summary>Cari ekleme ve düzenlemenin ortak doğrulaması (01-PROJE-TANIMI.md §4).</summary>
public sealed class CariInfoValidator : AbstractValidator<ICariInfo>
{
    public CariInfoValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Ünvan boş olamaz.")
            .MaximumLength(Cari.TitleMaxLength).WithMessage($"Ünvan en fazla {Cari.TitleMaxLength} karakter olabilir.");
        RuleFor(x => x.TaxNumber).ValidTaxNumber();
        RuleFor(x => x.TaxOffice).MaximumLength(Cari.TaxOfficeMaxLength)
            .WithMessage($"Vergi dairesi en fazla {Cari.TaxOfficeMaxLength} karakter olabilir.");
        RuleFor(x => x.Email!).ValidEmail().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Phone).MaximumLength(Cari.PhoneMaxLength)
            .WithMessage($"Telefon en fazla {Cari.PhoneMaxLength} karakter olabilir.");
        RuleFor(x => x.Address).MaximumLength(Cari.AddressMaxLength)
            .WithMessage($"Adres en fazla {Cari.AddressMaxLength} karakter olabilir.");
        RuleFor(x => x.City).MaximumLength(Cari.CityMaxLength)
            .WithMessage($"İl en fazla {Cari.CityMaxLength} karakter olabilir.");
        RuleFor(x => x.District).MaximumLength(Cari.DistrictMaxLength)
            .WithMessage($"İlçe en fazla {Cari.DistrictMaxLength} karakter olabilir.");
        RuleFor(x => x.ContactPerson).MaximumLength(Cari.ContactPersonMaxLength)
            .WithMessage($"Yetkili kişi en fazla {Cari.ContactPersonMaxLength} karakter olabilir.");
        RuleFor(x => x.Note).MaximumLength(Cari.NoteMaxLength)
            .WithMessage($"Not en fazla {Cari.NoteMaxLength} karakter olabilir.");
    }

    /// <summary>Boşlukları temizler; boş isteğe bağlı alanları null yapar.</summary>
    public static void Apply(ICariInfo source, Cari target)
    {
        target.Title = source.Title.Trim();
        target.TaxNumber = source.TaxNumber.Trim();
        target.TaxOffice = Clean(source.TaxOffice);
        target.Email = Clean(source.Email);
        target.Phone = Clean(source.Phone);
        target.Address = Clean(source.Address);
        target.City = Clean(source.City);
        target.District = Clean(source.District);
        target.ContactPerson = Clean(source.ContactPerson);
        target.Note = Clean(source.Note);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
