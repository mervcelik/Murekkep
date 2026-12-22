using Core.Application.Pipelines.Transaction;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Cariler.Models;
using Murekkep.Application.Features.Cariler.Rules;
using Murekkep.Application.Features.Invoices.Models;
using Murekkep.Application.Features.Invoices.Profiles;
using Murekkep.Application.Features.Invoices.Rules;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Invoices.Commands.CreateInvoice;

/// <summary>
/// Fatura girişi (elle veya XML önizlemesinden, K-034). Toplamlar sunucuda hesaplanır; ilişkili cari hareketi aynı
/// transaction'da oluşur. <see cref="NewCari"/> verilirse (<see cref="CariId"/> boş) cari de aynı işlemde açılır (K-075).
/// </summary>
public sealed record CreateInvoiceCommand(
    Guid CariId,
    InvoiceDirection Direction,
    InvoiceKind Kind,
    string InvoiceNo,
    Guid? Ettn,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    int? WithholdingTenths,
    IReadOnlyList<InvoiceLineInputModel> Lines,
    InvoiceSource Source = InvoiceSource.Manual,
    CariInputModel? NewCari = null) : IRequest<InvoiceDto>, IInvoiceInfo, IMayCreateCari, ITransactionalRequest
{
    internal sealed class Handler(
        IInvoiceRepository invoices,
        ICariRepository cariler,
        InvoiceBusinessRules rules,
        CariBusinessRules cariRules) : IRequestHandler<CreateInvoiceCommand, InvoiceDto>
    {
        public async Task<InvoiceDto> Handle(CreateInvoiceCommand request, CancellationToken cancellationToken)
        {
            await rules.EnsureUniqueAsync(request, exceptId: null, cancellationToken);

            Cari cari;
            if (request.NewCari is { } newCari)
            {
                await cariRules.EnsureTaxNumberUniqueAsync(newCari.TaxNumber, exceptId: null, cancellationToken);
                cari = new Cari { Id = Guid.CreateVersion7(), IsActive = true };
                CariInfoValidator.Apply(newCari, cari);
                await cariler.AddAsync(cari, cancellationToken);
                request = request with { CariId = cari.Id };
            }
            else
            {
                cari = await rules.EnsureCariExistsAsync(request.CariId, cancellationToken);
            }

            var invoice = new Invoice { Id = Guid.CreateVersion7(), Source = request.Source };
            InvoiceInfoValidator.Apply(request, invoice);
            await invoices.AddAsync(invoice, cancellationToken);
            await rules.SyncTransactionAsync(invoice, cancellationToken);
            return invoice.ToDto(cari.Title);
        }
    }
}

public sealed class CreateInvoiceCommandValidator : AbstractValidator<CreateInvoiceCommand>
{
    public CreateInvoiceCommandValidator()
    {
        Include(new InvoiceInfoValidator());
        RuleFor(x => x.Source).IsInEnum();
        RuleFor(x => x.NewCari!).SetValidator(new CariInfoValidator()).When(x => x.NewCari is not null);
        RuleFor(x => x.CariId).Empty().When(x => x.NewCari is not null)
            .WithMessage("Hem mevcut cari hem yeni cari verilemez.");
    }
}
