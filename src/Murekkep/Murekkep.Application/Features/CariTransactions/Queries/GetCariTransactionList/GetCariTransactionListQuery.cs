using Core.Application.Requests;
using Core.Application.Responses;
using Core.Persistence.Paging;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Features.Cariler.Rules;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Enums;
using Murekkep.Domain.Transactions;

namespace Murekkep.Application.Features.CariTransactions.Queries.GetCariTransactionList;

/// <summary><c>Balance</c>: bu hareket dahil yürüyen bakiye (Σ Borç − Σ Alacak; pozitif B, negatif A).</summary>
public sealed record CariTransactionListItemDto(
    Guid Id,
    TransactionType Type,
    DateOnly Date,
    DateOnly? DueDate,
    string? DocumentNo,
    string? Description,
    DebitCredit DebitCredit,
    decimal Amount,
    PaymentMethod? PaymentMethod,
    string? InstrumentNumber,
    TransactionSourceType SourceType,
    Guid SourceId,
    decimal Balance);

/// <summary>
/// Carinin hareketleri yürüyen bakiyeyle. Sıra: tarih, sonra oluşturulma sırası (aynı gün girilenler giriş sırasıyla).
/// <c>Descending</c> sadece gösterim sırasını çevirir; her satırın bakiyesi yine kronolojik sıraya göre hesaplanır.
/// </summary>
public sealed record GetCariTransactionListQuery(
    Guid CariId,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize,
    bool Descending = false) : IRequest<GetListResponse<CariTransactionListItemDto>>
{
    internal sealed class Handler(ICariTransactionRepository transactions, CariBusinessRules cariRules)
        : IRequestHandler<GetCariTransactionListQuery, GetListResponse<CariTransactionListItemDto>>
    {
        public async Task<GetListResponse<CariTransactionListItemDto>> Handle(GetCariTransactionListQuery request, CancellationToken cancellationToken)
        {
            await cariRules.GetAsync(request.CariId, tracking: false, cancellationToken);

            var all = transactions.Query().AsNoTracking().Where(t => t.CariId == request.CariId);
            var ordered = request.Descending
                ? all.OrderByDescending(t => t.Date).ThenByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
                : all.OrderBy(t => t.Date).ThenBy(t => t.CreatedAt).ThenBy(t => t.Id);

            var totalCount = await all.CountAsync(cancellationToken);
            var skip = (request.Page - 1) * request.PageSize;

            var rows = await ordered.Skip(skip).Take(request.PageSize)
                .Select(t => new CariTransactionListItemDto(
                    t.Id, t.Type, t.Date, t.DueDate, t.DocumentNo, t.Description, t.DebitCredit, t.AmountTry,
                    t.PaymentMethod, t.Instrument != null ? t.Instrument.Number : null, t.SourceType, t.SourceId, 0m))
                .ToListAsync(cancellationToken);

            // Sayfadan önceki satırların (gösterim sırasına göre) bakiyeye katkısı, tek SQL'de.
            var before = skip == 0 ? 0m : await ordered.Take(skip)
                .SumAsync(t => t.DebitCredit == DebitCredit.Debit ? t.AmountTry : -t.AmountTry, cancellationToken);

            var items = new List<CariTransactionListItemDto>(rows.Count);
            if (!request.Descending)
            {
                // Artan sıra: bakiye = öncekiler + bu satıra kadar olanlar.
                var running = before;
                foreach (var row in rows)
                {
                    running += TransactionRules.Signed(row.DebitCredit, row.Amount);
                    items.Add(row with { Balance = running });
                }
            }
            else
            {
                // Azalan sıra: en yeni satırın bakiyesi toplam bakiyedir; her adımda daha yeni satırın etkisi düşülür.
                var total = await all.SumAsync(t => t.DebitCredit == DebitCredit.Debit ? t.AmountTry : -t.AmountTry, cancellationToken);
                var running = total - before;
                foreach (var row in rows)
                {
                    items.Add(row with { Balance = running });
                    running -= TransactionRules.Signed(row.DebitCredit, row.Amount);
                }
            }

            return GetListResponse<CariTransactionListItemDto>.From(
                new Paginate<CariTransactionListItemDto>(items, request.Page, request.PageSize, totalCount), x => x);
        }
    }
}

public sealed class GetCariTransactionListQueryValidator : AbstractValidator<GetCariTransactionListQuery>
{
    public GetCariTransactionListQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, PageRequest.MaxPageSize);
    }
}
