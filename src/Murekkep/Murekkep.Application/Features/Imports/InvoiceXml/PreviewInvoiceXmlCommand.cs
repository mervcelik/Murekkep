using System.Globalization;
using Core.CrossCuttingConcerns.Exceptions;
using MediatR;
using Murekkep.Application.Features.Cariler.Models;
using Murekkep.Application.Features.Invoices.Models;
using Murekkep.Application.Features.Invoices.Rules;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;
using Murekkep.Domain.Files;
using Murekkep.Domain.Invoices;
using Murekkep.Domain.ValueObjects;

namespace Murekkep.Application.Features.Imports.InvoiceXml;

/// <summary>
/// e-Arşiv / e-Fatura XML'ini okur ve <b>kaydetmeden</b> fatura taslağı döner (01-PROJE-TANIMI.md §10.1).
/// Yön şirketin vergi numarasından bulunur; cari vergi numarasıyla eşleştirilir. Yüklenen dosya 30 gün saklanır (K-021).
/// Kayıt normal fatura oluşturma ucuyla yapılır (<c>source = Xml</c>).
/// </summary>
public sealed record PreviewInvoiceXmlCommand(string FileName, long Length, Stream Content) : IRequest<InvoiceXmlPreviewDto>
{
    public const long MaxSize = 5 * 1024 * 1024;
    public const string ContentType = "application/xml";
    private const int UnprocessableStatus = 422;
    private const decimal Tolerance = 0.01m;

    internal sealed class Handler(
        ICurrentUser currentUser,
        ICompanyRepository companies,
        ICariRepository cariler,
        IInvoiceRepository invoices,
        IStoredFileRepository files,
        IFileStorage storage,
        TimeProvider time) : IRequestHandler<PreviewInvoiceXmlCommand, InvoiceXmlPreviewDto>
    {
        public async Task<InvoiceXmlPreviewDto> Handle(PreviewInvoiceXmlCommand request, CancellationToken cancellationToken)
        {
            var fileName = FileNames.SanitizeUploaded(request.FileName, "fatura.xml");
            if (!fileName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                throw new BusinessException(ImportErrors.XmlInvalid, "Sadece .xml uzantılı fatura dosyası yüklenebilir.");

            using var buffer = await ImportFiles.ReadWithLimitAsync(
                request.Content, request.Length, MaxSize, ImportErrors.XmlTooLarge, "XML dosyası 5 MB'tan büyük olamaz.", cancellationToken);
            var parsed = UblTrInvoiceParser.Parse(buffer);

            if (parsed.Currency != Cari.DefaultCurrency)
                throw new BusinessException(ImportErrors.XmlCurrency,
                    $"Sadece TL faturalar desteklenir. Bu faturanın para birimi: {parsed.Currency}.", UnprocessableStatus);

            var companyId = currentUser.CompanyId ?? throw new AuthorizationException("Şirket bilgisi bulunamadı.");
            var company = await companies.GetAsync(c => c.Id == companyId, enableTracking: false, cancellationToken: cancellationToken)
                ?? throw new NotFoundException("Şirket bulunamadı.");

            var kind = parsed.TypeCode is "IADE" or "TEVKIFATIADE" ? InvoiceKind.Return : InvoiceKind.Normal;
            var weAreSupplier = WeAreSupplier(parsed, company.TaxNumber);
            // İade faturasını iadeyi yapan keser: müşterinin bize kestiği iade = satış iadesi; bizim kestiğimiz = alış iadesi.
            var direction = weAreSupplier == (kind == InvoiceKind.Normal) ? InvoiceDirection.Sales : InvoiceDirection.Purchase;
            var counterparty = weAreSupplier ? parsed.Customer : parsed.Supplier;
            var warnings = new List<ImportWarning>();

            Cari? cari = null;
            if (counterparty.TaxNumber is { } taxNumber)
                cari = await cariler.GetAsync(c => c.TaxNumber == taxNumber, enableTracking: false, cancellationToken: cancellationToken);
            if (cari is null)
                warnings.Add(new(ImportWarningCodes.CariNotFound,
                    $"\"{counterparty.Title}\" carilerinizde yok. Fatura kaydedilirken XML'deki bilgilerle yeni cari açılacak."));
            else if (!cari.IsActive)
                warnings.Add(new(ImportWarningCodes.CariInactive, $"\"{cari.Title}\" carisi pasif durumda."));

            var lines = parsed.Lines.Select((l, i) => ToInput(l, i + 1, warnings)).ToList();
            var withholding = WithholdingTenths(parsed.WithholdingPercent, warnings);
            var draft = new InvoiceXmlDraft(
                direction,
                kind,
                parsed.InvoiceNo,
                parsed.Ettn,
                parsed.IssueDate,
                parsed.DueDate is { } due && due >= parsed.IssueDate ? due : null,
                withholding,
                cari?.Id,
                cari?.Title,
                cari is null ? NewCariOf(counterparty) : null,
                lines);

            if (parsed.Ettn is { } ettn && await invoices.AnyAsync(i => i.Ettn == ettn, cancellationToken: cancellationToken))
                warnings.Add(new(ImportWarningCodes.EttnExists, "Bu ETTN ile kayıtlı bir fatura zaten var; aynı faturayı ikinci kez kaydedemezsiniz."));
            var invoiceNo = parsed.InvoiceNo;
            if (await invoices.AnyAsync(i => i.Direction == direction && i.InvoiceNo == invoiceNo, cancellationToken: cancellationToken))
                warnings.Add(new(ImportWarningCodes.InvoiceNoExists, $"{parsed.InvoiceNo} numaralı bir fatura zaten kayıtlı."));

            var calculated = Calculate(draft);
            var xmlTotals = new InvoiceXmlTotals(
                parsed.Totals.TaxExclusive, parsed.Totals.Vat, parsed.Totals.TaxInclusive, parsed.Totals.Withholding, parsed.Totals.Payable);
            if (Math.Abs(calculated.PayableTotal - xmlTotals.PayableTotal) > Tolerance || Math.Abs(calculated.VatTotal - xmlTotals.VatTotal) > Tolerance)
                warnings.Add(new(ImportWarningCodes.TotalMismatch,
                    $"Hesaplanan ödenecek tutar ({Tl(calculated.PayableTotal)}) XML'deki tutardan ({Tl(xmlTotals.PayableTotal)}) farklı. Kalemleri kontrol edin."));

            var stored = await StoreAsync(companyId, parsed.IssueDate.Year, fileName, buffer, cancellationToken);
            return new InvoiceXmlPreviewDto(stored.Id, fileName, parsed.ProfileId, parsed.TypeCode, draft, xmlTotals, calculated, parsed.Notes, warnings);
        }

        /// <summary>Satıcı vergi no = şirket → şirket satıcı; alıcı vergi no = şirket → şirket alıcı (§10.1).</summary>
        private static bool WeAreSupplier(ParsedInvoice parsed, string companyTaxNumber)
        {
            if (parsed.Supplier.TaxNumber == companyTaxNumber) return true;
            if (parsed.Customer.TaxNumber == companyTaxNumber) return false;
            throw new BusinessException(ImportErrors.XmlNotOurs,
                $"Bu fatura şirketinize ait değil: satıcı ({parsed.Supplier.TaxNumber ?? "-"}) ve alıcı ({parsed.Customer.TaxNumber ?? "-"}) " +
                $"vergi numaralarından hiçbiri şirketinizin vergi numarasıyla ({companyTaxNumber}) eşleşmiyor.", UnprocessableStatus);
        }

        private static CariInputModel NewCariOf(ParsedParty party) => new(
            Truncate(party.Title, Cari.TitleMaxLength)!,
            party.TaxNumber ?? string.Empty,
            Truncate(party.TaxOffice, Cari.TaxOfficeMaxLength),
            Truncate(party.Email, Cari.EmailMaxLength),
            Truncate(party.Phone, Cari.PhoneMaxLength),
            Truncate(party.Address, Cari.AddressMaxLength),
            Truncate(party.City, Cari.CityMaxLength),
            Truncate(party.District, Cari.DistrictMaxLength),
            ContactPerson: null,
            Note: null);

        private static InvoiceLineInputModel ToInput(ParsedLine line, int lineNo, List<ImportWarning> warnings)
        {
            var quantity = decimal.Round(line.Quantity, 4, MidpointRounding.AwayFromZero);
            var unitPrice = decimal.Round(line.UnitPrice, 4, MidpointRounding.AwayFromZero);
            if (quantity != line.Quantity || unitPrice != line.UnitPrice)
                warnings.Add(new(ImportWarningCodes.Rounded, $"{lineNo}. kalemde miktar veya birim fiyat 4 ondalığa yuvarlandı."));

            string? unitCode = line.UnitCode ?? "C62";
            string? unitName = null;
            if (!UnitCodes.IsKnown(unitCode))
            {
                unitName = Truncate(unitCode, UnitCodes.NameMaxLength);
                unitCode = null;
                warnings.Add(new(ImportWarningCodes.UnknownUnit, $"{lineNo}. kalemin birimi ({line.UnitCode}) listede yok; \"Diğer\" olarak aktarıldı."));
            }

            var vatRate = 0;
            if (line.VatPercent is { } percent)
            {
                vatRate = (int)decimal.Round(percent, 0, MidpointRounding.AwayFromZero);
                if (vatRate != percent || !InvoiceRules.VatRates.Contains(vatRate))
                    warnings.Add(new(ImportWarningCodes.UnsupportedVatRate, $"{lineNo}. kalemin KDV oranı (%{percent.ToString("0.##", CultureInfo.InvariantCulture)}) desteklenmiyor; formda düzeltin."));
            }

            var (discountType, discountValue) = Discount(line, quantity, unitPrice);
            return new InvoiceLineInputModel(
                Truncate(line.Description, InvoiceLine.DescriptionMaxLength) ?? string.Empty,
                quantity, unitCode, unitName, unitPrice, discountType, discountValue, vatRate);
        }

        /// <summary>İskonto oranla hesaplandığında XML'deki tutar çıkıyorsa oran, yoksa tutar olarak aktarılır (K-060).</summary>
        private static (DiscountType, decimal) Discount(ParsedLine line, decimal quantity, decimal unitPrice)
        {
            if (line.DiscountAmount <= 0) return (DiscountType.None, 0);
            if (line.DiscountRate is { } rate and <= 100 && decimal.Round(rate, 4) == rate &&
                Money.RoundAmount(quantity * unitPrice * rate / 100) == line.DiscountAmount)
                return (DiscountType.Rate, rate);
            return (DiscountType.Amount, Money.RoundAmount(line.DiscountAmount));
        }

        /// <summary>UBL-TR tevkifat yüzdesi (ör. 50, 90) → onda bir (5/10, 9/10) (K-058).</summary>
        private static int? WithholdingTenths(decimal? percent, List<ImportWarning> warnings)
        {
            if (percent is not { } p) return null;
            if (p % 10 == 0 && p / 10 is >= InvoiceRules.MinWithholdingTenths and <= InvoiceRules.MaxWithholdingTenths)
                return (int)(p / 10);
            warnings.Add(new(ImportWarningCodes.UnsupportedWithholding,
                $"Tevkifat oranı (%{p.ToString("0.##", CultureInfo.InvariantCulture)}) onda bir olarak ifade edilemiyor; formda seçin."));
            return null;
        }

        /// <summary>Taslağı sunucunun kayıtta kullanacağı kurallarla hesaplar (kaydetmeden).</summary>
        private static InvoiceXmlTotals Calculate(InvoiceXmlDraft draft)
        {
            var valid = draft.Lines.All(l => InvoiceRules.VatRates.Contains(l.VatRate) && l.Quantity > 0 && l.UnitPrice >= 0);
            if (!valid) return new InvoiceXmlTotals(0, 0, 0, 0, 0);

            var invoice = new Invoice();
            InvoiceInfoValidator.Apply(new DraftInfo(draft), invoice);
            return new InvoiceXmlTotals(invoice.NetTotal, invoice.VatTotal, invoice.GrandTotal, invoice.WithholdingAmount, invoice.PayableTotal);
        }

        private async Task<StoredFile> StoreAsync(Guid companyId, int year, string fileName, MemoryStream buffer, CancellationToken cancellationToken)
        {
            var path = $"{companyId}/{year}/import-xml/{Guid.NewGuid():N}.xml";
            buffer.Position = 0;
            await storage.SaveAsync(path, buffer, cancellationToken);
            try
            {
                var stored = await files.AddAsync(new StoredFile
                {
                    Id = Guid.CreateVersion7(),
                    Kind = StoredFileKind.ImportXml,
                    Path = path,
                    FileName = fileName,
                    ContentType = ContentType,
                    Size = buffer.Length,
                    ExpiresAt = FileRetention.ExpiresAt(StoredFileKind.ImportXml, time.GetUtcNow().UtcDateTime),
                }, cancellationToken);
                return stored;
            }
            catch
            {
                await storage.DeleteAsync(path, CancellationToken.None);
                throw;
            }
        }

        private static string Tl(decimal amount) => amount.ToString("N2", CultureInfo.GetCultureInfo("tr-TR")) + " TL";

        private static string? Truncate(string? value, int max) =>
            value is null ? null : value.Length <= max ? value : value[..max];
    }

    private sealed record DraftInfo(InvoiceXmlDraft Draft) : IInvoiceInfo
    {
        public Guid CariId => Guid.Empty;
        public InvoiceDirection Direction => Draft.Direction;
        public InvoiceKind Kind => Draft.Kind;
        public string InvoiceNo => Draft.InvoiceNo;
        public Guid? Ettn => Draft.Ettn;
        public DateOnly InvoiceDate => Draft.InvoiceDate;
        public DateOnly? DueDate => Draft.DueDate;
        public int? WithholdingTenths => Draft.WithholdingTenths;
        public IReadOnlyList<InvoiceLineInputModel> Lines => Draft.Lines;
    }
}
