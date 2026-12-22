using Core.Application.Requests;
using Core.Application.Responses;
using Core.Persistence.Paging;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Mail.Models;
using Murekkep.Application.Features.Mail.Rules;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Mail.Queries.GetMailLogs;

/// <summary>Gönderim geçmişi, en yeni önce. Fatura veya cari ile süzülebilir (fatura/cari ekranındaki geçmiş).</summary>
public sealed record GetMailLogsQuery(
    MailKind? Kind,
    MailStatus? Status,
    Guid? InvoiceId,
    Guid? CariId,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize) : IRequest<GetListResponse<MailLogDto>>
{
    internal sealed class Handler(IMailLogRepository logs, IInvoiceRepository invoices, ICariRepository cariler)
        : IRequestHandler<GetMailLogsQuery, GetListResponse<MailLogDto>>
    {
        public async Task<GetListResponse<MailLogDto>> Handle(GetMailLogsQuery request, CancellationToken cancellationToken)
        {
            var query = logs.Query();
            if (request.Kind is { } kind) query = query.Where(l => l.Kind == kind);
            if (request.Status is { } status) query = query.Where(l => l.Status == status);
            if (request.InvoiceId is { } invoiceId) query = query.Where(l => l.InvoiceId == invoiceId);
            if (request.CariId is { } cariId) query = query.Where(l => l.CariId == cariId);

            var rows = from l in query
                       join i in invoices.Query() on l.InvoiceId equals i.Id into ig
                       from i in ig.DefaultIfEmpty()
                       join c in cariler.Query() on l.CariId equals c.Id into cg
                       from c in cg.DefaultIfEmpty()
                       orderby l.CreatedAt descending, l.Id
                       select new Row(l.Id, l.Kind, l.Status, l.Recipients, l.BccSelf, l.Subject, l.InvoiceId,
                           i == null ? null : i.InvoiceNo, l.CariId, c == null ? null : c.Title, l.Year, l.Attempts, l.Error,
                           l.CreatedAt, l.SentAt);

            var page = await rows.ToPaginateAsync(request.Page, request.PageSize, cancellationToken);
            return GetListResponse<MailLogDto>.From(page, r => new MailLogDto(r.Id, r.Kind, r.Status,
                MailBusinessRules.SplitAddresses(r.Recipients), r.BccSelf, r.Subject, r.InvoiceId, r.InvoiceNo, r.CariId, r.CariTitle,
                r.Year, r.Attempts, r.Error, r.CreatedAt, r.SentAt));
        }
    }

    private sealed record Row(
        Guid Id, MailKind Kind, MailStatus Status, string Recipients, bool BccSelf, string Subject, Guid? InvoiceId,
        string? InvoiceNo, Guid? CariId, string? CariTitle, int? Year, int Attempts, string? Error, DateTime CreatedAt,
        DateTime? SentAt);
}

public sealed class GetMailLogsQueryValidator : AbstractValidator<GetMailLogsQuery>
{
    public GetMailLogsQueryValidator()
    {
        RuleFor(x => x.Kind).IsInEnum().When(x => x.Kind is not null);
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status is not null);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, PageRequest.MaxPageSize);
    }
}
