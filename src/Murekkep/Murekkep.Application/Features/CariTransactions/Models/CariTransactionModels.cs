using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.CariTransactions.Models;

/// <summary>Çek/senet bilgisi girişi (K-035). Türde kullanılmayan alanlar kaydedilmez.</summary>
public sealed record InstrumentInputModel(string? Number, string? BankName, string? BranchName, string? PartyName);

/// <summary>Elle girilen hareketin (tahsilat, ödeme, çek, senet, dekont) oluştur/güncelle ortak alanları.</summary>
public interface ICariTransactionInfo
{
    Guid CariId { get; }
    TransactionType Type { get; }
    DateOnly Date { get; }
    DateOnly? DueDate { get; }
    string? DocumentNo { get; }
    string? Description { get; }
    decimal Amount { get; }
    PaymentMethod? PaymentMethod { get; }
    InstrumentInputModel? Instrument { get; }
}

public sealed record InstrumentDto(string Number, string? BankName, string? BranchName, string? PartyName)
{
    public static InstrumentDto? From(TransactionInstrument? i) =>
        i is null ? null : new InstrumentDto(i.Number, i.BankName, i.BranchName, i.PartyName);
}

public sealed record CariTransactionDto(
    Guid Id,
    Guid CariId,
    string CariTitle,
    TransactionType Type,
    DateOnly Date,
    DateOnly? DueDate,
    string? DocumentNo,
    string? Description,
    DebitCredit DebitCredit,
    decimal Amount,
    PaymentMethod? PaymentMethod,
    InstrumentDto? Instrument,
    TransactionSourceType SourceType,
    Guid SourceId,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static CariTransactionDto From(CariTransaction t, string cariTitle) => new(
        t.Id, t.CariId, cariTitle, t.Type, t.Date, t.DueDate, t.DocumentNo, t.Description, t.DebitCredit, t.Amount,
        t.PaymentMethod, InstrumentDto.From(t.Instrument), t.SourceType, t.SourceId, t.CreatedAt, t.UpdatedAt);
}

/// <summary>Tarih itibarıyla bakiye. <c>Balance</c> = Σ Borç − Σ Alacak; pozitif → B (cari borçlu), negatif → A.</summary>
public sealed record CariBalanceDto(Guid CariId, DateOnly? AsOf, decimal DebitTotal, decimal CreditTotal, decimal Balance);
