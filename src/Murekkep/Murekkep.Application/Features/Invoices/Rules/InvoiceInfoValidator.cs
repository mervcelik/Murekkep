using FluentValidation;
using Murekkep.Application.Features.Invoices.Models;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;
using Murekkep.Domain.Invoices;
using Murekkep.Domain.ValueObjects;

namespace Murekkep.Application.Features.Invoices.Rules;

/// <summary>Oluştur/güncelle ortak doğrulaması ve alanların entity'ye aktarımı.</summary>
public sealed class InvoiceInfoValidator : AbstractValidator<IInvoiceInfo>
{
    public const int MaxLines = 500;

    public InvoiceInfoValidator()
    {
        RuleFor(x => x.CariId).NotEmpty().WithMessage("Cari seçin.")
            .When(x => x is not IMayCreateCari { NewCari: not null });
        RuleFor(x => x.Direction).IsInEnum();
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.InvoiceNo)
            .NotEmpty().WithMessage("Fatura numarası boş olamaz.")
            .MaximumLength(Invoice.InvoiceNoMaxLength);
        RuleFor(x => x.Ettn).NotEqual(Guid.Empty).WithMessage("ETTN geçersiz.");
        RuleFor(x => x.InvoiceDate).NotEmpty().WithMessage("Fatura tarihi boş olamaz.");
        RuleFor(x => x.DueDate)
            .GreaterThanOrEqualTo(x => x.InvoiceDate).When(x => x.DueDate is not null)
            .WithMessage("Vade tarihi fatura tarihinden önce olamaz.");
        RuleFor(x => x.WithholdingTenths)
            .InclusiveBetween(InvoiceRules.MinWithholdingTenths, InvoiceRules.MaxWithholdingTenths)
            .When(x => x.WithholdingTenths is not null)
            .WithMessage("Tevkifat oranı 1/10 ile 10/10 arasında olmalı.");

        RuleFor(x => x.Lines)
            .NotEmpty().WithMessage("Faturada en az bir kalem olmalı.")
            .Must(l => l.Count <= MaxLines).WithMessage($"Bir faturada en fazla {MaxLines} kalem olabilir.");
        RuleForEach(x => x.Lines).SetValidator(new LineValidator());
    }

    private sealed class LineValidator : AbstractValidator<InvoiceLineInputModel>
    {
        private const decimal MaxAmount = 999_999_999_999m;

        public LineValidator()
        {
            RuleFor(l => l.Description)
                .NotEmpty().WithMessage("Kalem açıklaması boş olamaz.")
                .MaximumLength(InvoiceLine.DescriptionMaxLength);
            RuleFor(l => l.Quantity)
                .GreaterThan(0).WithMessage("Miktar sıfırdan büyük olmalı.")
                .LessThanOrEqualTo(MaxAmount)
                .Must(HasAtMostFourDecimals).WithMessage("Miktar en fazla 4 ondalık basamak olabilir.");
            RuleFor(l => l.UnitPrice)
                .GreaterThanOrEqualTo(0).WithMessage("Birim fiyat negatif olamaz.")
                .LessThanOrEqualTo(MaxAmount)
                .Must(HasAtMostFourDecimals).WithMessage("Birim fiyat en fazla 4 ondalık basamak olabilir.");
            // Çarpım tutar sütununa (decimal(18,2)) sığmalı; 500 kalemin KDV'li toplamı da bu sınırla sığar.
            RuleFor(l => l)
                .Must(l => l.Quantity * l.UnitPrice <= MaxAmount)
                .When(l => l.Quantity is > 0 and <= MaxAmount && l.UnitPrice is >= 0 and <= MaxAmount)
                .WithName(nameof(InvoiceLineInputModel.UnitPrice))
                .OverridePropertyName(nameof(InvoiceLineInputModel.UnitPrice))
                .WithMessage("Kalem tutarı çok büyük.");
            RuleFor(l => l.VatRate)
                .Must(r => InvoiceRules.VatRates.Contains(r))
                .WithMessage($"KDV oranı {string.Join(", ", InvoiceRules.VatRates.Select(r => "%" + r))} olabilir.");

            RuleFor(l => l.UnitCode)
                .Must(c => UnitCodes.IsKnown(c!)).When(l => l.UnitCode is not null)
                .WithMessage("Bilinmeyen birim.");
            RuleFor(l => l.UnitName)
                .NotEmpty().When(l => l.UnitCode is null).WithMessage("Birim adı boş olamaz.")
                .MaximumLength(UnitCodes.NameMaxLength);

            RuleFor(l => l.DiscountType).IsInEnum();
            RuleFor(l => l.DiscountValue)
                .Equal(0).When(l => l.DiscountType == DiscountType.None)
                .WithMessage("İskonto türü seçilmeden iskonto girilemez.");
            RuleFor(l => l.DiscountValue)
                .InclusiveBetween(0, 100).When(l => l.DiscountType == DiscountType.Rate)
                .WithMessage("İskonto oranı %0 ile %100 arasında olmalı.");
            RuleFor(l => l.DiscountValue)
                .GreaterThanOrEqualTo(0).When(l => l.DiscountType == DiscountType.Amount)
                .WithMessage("İskonto tutarı negatif olamaz.");
            RuleFor(l => l)
                .Must(l => Money.RoundAmount(l.DiscountValue) <= Money.RoundAmount(l.Quantity * l.UnitPrice))
                .When(l => l.DiscountType == DiscountType.Amount && l.Quantity <= MaxAmount && l.UnitPrice <= MaxAmount)
                .WithName(nameof(InvoiceLineInputModel.DiscountValue))
                .OverridePropertyName(nameof(InvoiceLineInputModel.DiscountValue))
                .WithMessage("İskonto tutarı kalem tutarından büyük olamaz.");
        }

        private static bool HasAtMostFourDecimals(decimal value) => decimal.Round(value, 4) == value;
    }

    /// <summary>Girilen alanları faturaya aktarır, kalemleri yeniden kurar ve toplamları sunucuda hesaplar.</summary>
    public static void Apply(IInvoiceInfo info, Invoice invoice)
    {
        invoice.CariId = info.CariId;
        invoice.Direction = info.Direction;
        invoice.Kind = info.Kind;
        invoice.InvoiceNo = info.InvoiceNo.Trim();
        invoice.Ettn = info.Ettn;
        invoice.InvoiceDate = info.InvoiceDate;
        invoice.DueDate = info.DueDate;
        invoice.WithholdingTenths = info.WithholdingTenths;

        // Kalemler her kayıtta baştan kurulur: eski kalemler (takip ediliyorsa) silinir, yenileri eklenir.
        invoice.Lines.Clear();
        var lineNo = 1;
        foreach (var line in info.Lines)
        {
            var description = line.Description.Trim();
            invoice.Lines.Add(new InvoiceLine
            {
                LineNo = lineNo++,
                Description = description,
                SearchText = InvoiceLine.NormalizeSearchText(description),
                Quantity = line.Quantity,
                UnitCode = line.UnitCode,
                UnitName = line.UnitCode is { } code ? UnitCodes.All[code] : line.UnitName!.Trim(),
                UnitPrice = line.UnitPrice,
                DiscountType = line.DiscountType,
                DiscountValue = line.DiscountType == DiscountType.None ? 0 : line.DiscountValue,
                VatRate = line.VatRate,
            });
        }

        invoice.Recalculate();
    }
}
