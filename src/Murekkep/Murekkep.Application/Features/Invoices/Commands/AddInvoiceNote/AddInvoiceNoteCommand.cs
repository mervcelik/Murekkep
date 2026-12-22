using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Invoices.Models;
using Murekkep.Application.Features.Invoices.Rules;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Invoices.Commands.AddInvoiceNote;

/// <summary>Faturaya not ekler. Tutarları ve cari hareketini etkilemez.</summary>
public sealed record AddInvoiceNoteCommand(Guid InvoiceId, string Text) : IRequest<InvoiceNoteDto>
{
    internal sealed class Handler(
        IInvoiceRepository invoices,
        IUserRepository users,
        InvoiceBusinessRules rules,
        ICurrentUser currentUser) : IRequestHandler<AddInvoiceNoteCommand, InvoiceNoteDto>
    {
        public async Task<InvoiceNoteDto> Handle(AddInvoiceNoteCommand request, CancellationToken cancellationToken)
        {
            var invoice = await rules.GetAsync(request.InvoiceId, cancellationToken);
            var author = await users.GetAsync(u => u.Id == currentUser.UserId, enableTracking: false, cancellationToken: cancellationToken);

            // Id boş bırakılır: takip edilen koleksiyona eklenen ve anahtarı dolu olan kayıt EF'te "var olan" sayılır.
            var note = new InvoiceNote
            {
                InvoiceId = invoice.Id,
                Text = request.Text.Trim(),
                AuthorName = author?.FullName ?? string.Empty,
            };
            invoice.Notes.Add(note);
            await invoices.SaveChangesAsync(cancellationToken);
            return new InvoiceNoteDto(note.Id, note.Text, note.AuthorName, note.CreatedAt);
        }
    }
}

public sealed class AddInvoiceNoteCommandValidator : AbstractValidator<AddInvoiceNoteCommand>
{
    public AddInvoiceNoteCommandValidator() =>
        RuleFor(x => x.Text)
            .NotEmpty().WithMessage("Not boş olamaz.")
            .MaximumLength(InvoiceNote.TextMaxLength);
}
