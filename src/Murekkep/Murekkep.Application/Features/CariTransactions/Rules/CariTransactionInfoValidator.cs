using FluentValidation;
using Murekkep.Application.Features.CariTransactions.Models;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;
using Murekkep.Domain.Transactions;
using Murekkep.Domain.ValueObjects;

namespace Murekkep.Application.Features.CariTransactions.Rules;

/// <summary>
/// Elle girilen hareketin doğrulaması ve entity'ye aktarımı. Ödeme şekli sadece tahsilat/ödemede, çek/senet bilgisi
/// sadece çek/senette tutulur; başka türde gönderilirse yok sayılır (form tür değiştirince eski alanlar kalabilir).
/// </summary>
public sealed class CariTransactionInfoValidator : AbstractValidator<ICariTransactionInfo>
{
    /// <summary>decimal(18,2) sınırı.</summary>
    public const decimal MaxAmount = 9_999_999_999_999_999.99m;

    public CariTransactionInfoValidator()
    {
        RuleFor(x => x.CariId).NotEmpty().WithMessage("Cari seçin.");
        RuleFor(x => x.Type)
            .IsInEnum()
            .Must(TransactionRules.IsManual).WithMessage("Fatura hareketleri fatura üzerinden girilir.");
        RuleFor(x => x.Date).NotEmpty().WithMessage("Tarih boş olamaz.");
        RuleFor(x => x.DueDate)
            .NotNull().When(x => TransactionRules.HasInstrument(x.Type)).WithMessage("Vade tarihi boş olamaz.");
        RuleFor(x => x.DueDate)
            .GreaterThanOrEqualTo(x => x.Date).When(x => x.DueDate is not null)
            .WithMessage("Vade tarihi hareket tarihinden önce olamaz.");
        RuleFor(x => x.DocumentNo).MaximumLength(CariTransaction.DocumentNoMaxLength);
        RuleFor(x => x.Description).MaximumLength(CariTransaction.DescriptionMaxLength);
        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Tutar sıfırdan büyük olmalı.")
            .LessThanOrEqualTo(MaxAmount).WithMessage("Tutar çok büyük.")
            .Must(a => decimal.Round(a, 2) == a).WithMessage("Tutar en fazla 2 ondalık haneli olabilir.");

        RuleFor(x => x.PaymentMethod)
            .NotNull().WithMessage("Ödeme şeklini seçin.")
            .IsInEnum()
            .When(x => TransactionRules.HasPaymentMethod(x.Type));

        RuleFor(x => x.Instrument)
            .NotNull().WithMessage("Çek/senet bilgisi boş olamaz.")
            .When(x => TransactionRules.HasInstrument(x.Type));

        When(x => TransactionRules.HasInstrument(x.Type) && x.Instrument is not null, () =>
        {
            RuleFor(x => x.Instrument!.Number)
                .NotEmpty().WithMessage(x => TransactionRules.IsCheque(x.Type) ? "Çek numarası boş olamaz." : "Senet numarası boş olamaz.")
                .MaximumLength(TransactionInstrument.NumberMaxLength);
            RuleFor(x => x.Instrument!.BankName)
                .NotEmpty().When(x => TransactionRules.IsCheque(x.Type)).WithMessage("Banka adı boş olamaz.")
                .MaximumLength(TransactionInstrument.BankMaxLength);
            RuleFor(x => x.Instrument!.BranchName)
                .MaximumLength(TransactionInstrument.BranchMaxLength);
            RuleFor(x => x.Instrument!.PartyName)
                .MaximumLength(TransactionInstrument.PartyMaxLength);
        });
    }

    /// <summary>Alanları entity'ye aktarır; yön türden gelir, tutar TL'dir (K-033).</summary>
    public static void Apply(ICariTransactionInfo info, CariTransaction transaction)
    {
        transaction.CariId = info.CariId;
        transaction.Type = info.Type;
        transaction.DebitCredit = TransactionRules.DebitCreditOf(info.Type);
        transaction.Date = info.Date;
        transaction.DueDate = info.DueDate;
        transaction.DocumentNo = Clean(info.DocumentNo);
        transaction.Description = Clean(info.Description);
        transaction.Amount = Money.RoundAmount(info.Amount);
        transaction.Currency = Money.Try;
        transaction.ExchangeRate = 1m;
        transaction.AmountTry = transaction.Amount;
        transaction.PaymentMethod = TransactionRules.HasPaymentMethod(info.Type) ? info.PaymentMethod : null;

        if (!TransactionRules.HasInstrument(info.Type) || info.Instrument is null)
        {
            transaction.Instrument = null;
            return;
        }

        // Mevcut nesne güncellenir (owned tipte örneği değiştirmek EF'te sil+ekle olur).
        var instrument = transaction.Instrument ?? new TransactionInstrument();
        var isCheque = TransactionRules.IsCheque(info.Type);
        var isReceived = info.Type is TransactionType.ReceivedCheque or TransactionType.ReceivedNote;
        instrument.Number = info.Instrument.Number!.Trim();
        instrument.BankName = isCheque ? Clean(info.Instrument.BankName) : null;
        instrument.BranchName = isCheque ? Clean(info.Instrument.BranchName) : null;
        instrument.PartyName = isReceived ? Clean(info.Instrument.PartyName) : null;
        transaction.Instrument = instrument;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
