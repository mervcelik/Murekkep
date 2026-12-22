using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;
using Murekkep.Persistence.Contexts;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>
/// Faz 9: şirket SMTP'si ile mail (Mailpit'e gerçek gönderim) — ayarlar ve şifre güvenliği, test maili, şablonlar,
/// fatura maili (ek = resmi PDF'in kendisi), ekstre maili, hata kaydı, günlük sınır, kiracı izolasyonu.
/// </summary>
public sealed class MailTests(ApiFactory factory) : IAsyncLifetime
{
    private const string SmtpPassword = "UygulamaSifresi-9x7";

    /// <summary>1×1 piksel geçerli PNG.</summary>
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    private readonly TestApi _api = new(factory);
    private readonly Fixtures _fx = new(new TestApi(factory));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private object Smtp(string fromAddress = "muhasebe@ornek.test", string? password = SmtpPassword, int? port = null, bool bcc = false) => new
    {
        host = factory.MailpitHost,
        port = port ?? factory.MailpitSmtpPortMapped,
        security = "None",
        username = "muhasebe",
        password,
        fromName = "Örnek Muhasebe",
        fromAddress,
        bccSelfByDefault = bcc,
    };

    private async Task<string> ConfiguredCompanyAsync(string email = "ayse@firma.com", string tax = "1234567890", string title = "Örnek Ticaret A.Ş.")
    {
        var (token, _) = await _fx.CompanyAsync(email, tax, title);
        var put = await _api.PutAsync(token, "/api/v1/mail/settings", Smtp());
        put.StatusCode.Should().Be(HttpStatusCode.OK, await put.Content.ReadAsStringAsync(Ct));
        return token;
    }

    private static byte[] FakePdf()
    {
        var bytes = new byte[3000];
        Encoding.ASCII.GetBytes("%PDF-1.7\n").CopyTo(bytes, 0);
        for (var i = 9; i < bytes.Length; i++) bytes[i] = (byte)('a' + i * 7 % 26);
        return bytes;
    }

    private async Task<(Guid InvoiceId, Guid CariId)> InvoiceAsync(string token, string cariTitle = "Deniz Gıda Ltd. Şti.", string? email = "deniz@musteri.test")
    {
        var cari = await _api.PostAsync(token, "/api/v1/cariler", new { title = cariTitle, taxNumber = "1111111114", email });
        cari.StatusCode.Should().Be(HttpStatusCode.Created, await cari.Content.ReadAsStringAsync(Ct));
        var cariId = (await TestApi.ReadJsonAsync(cari)).GetProperty("id").GetGuid();
        var invoiceId = await _fx.InvoiceAsync(token, cariId, "Sales", "Normal", "SAT2026-0042", new DateOnly(2026, 12, 10),
            new DateOnly(2027, 1, 9), [new Fixtures.Line("Danışmanlık", 1, 1000, 20)]);
        return (invoiceId, cariId);
    }

    private async Task<JsonElement> JsonAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        response.StatusCode.Should().Be(expected, await response.Content.ReadAsStringAsync(Ct));
        return await TestApi.ReadJsonAsync(response);
    }

    [Fact]
    public async Task Ayarlar_sifre_sifreli_saklanir_ve_yanitta_hic_donmez()
    {
        var (token, companyId) = await _fx.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");

        var empty = await JsonAsync(await _api.GetAsync(token, "/api/v1/mail/settings"), HttpStatusCode.OK);
        empty.GetProperty("isConfigured").GetBoolean().Should().BeFalse();
        empty.GetProperty("fromName").GetString().Should().Be("Örnek Ticaret A.Ş.");
        empty.GetProperty("dailyLimit").GetInt32().Should().Be(200);

        var put = await _api.PutAsync(token, "/api/v1/mail/settings", Smtp(bcc: true));
        var putText = await put.Content.ReadAsStringAsync(Ct);
        put.StatusCode.Should().Be(HttpStatusCode.OK, putText);
        putText.Should().NotContain(SmtpPassword).And.NotContainEquivalentOf("\"password\"");
        var saved = JsonDocument.Parse(putText).RootElement;
        saved.GetProperty("hasPassword").GetBoolean().Should().BeTrue();
        saved.GetProperty("bccSelfByDefault").GetBoolean().Should().BeTrue();

        var getText = await (await _api.GetAsync(token, "/api/v1/mail/settings")).Content.ReadAsStringAsync(Ct);
        getText.Should().NotContain(SmtpPassword);

        // Veritabanında düz metin yok; Data Protection ile çözülür.
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var row = await db.MailSettings.IgnoreQueryFilters().SingleAsync(s => s.CompanyId == companyId, Ct);
            row.EncryptedPassword.Should().NotBeNullOrEmpty().And.NotContain(SmtpPassword);
            var protector = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector("Murekkep.MailSettings.Password.v1");
            protector.Unprotect(row.EncryptedPassword!).Should().Be(SmtpPassword);
        }

        // Şifre boş gönderilirse korunur; kullanıcı adı silinirse şifre de silinir.
        (await JsonAsync(await _api.PutAsync(token, "/api/v1/mail/settings", Smtp(password: null)), HttpStatusCode.OK))
            .GetProperty("hasPassword").GetBoolean().Should().BeTrue();
        var noUser = new Dictionary<string, object?>
        {
            ["host"] = factory.MailpitHost, ["port"] = factory.MailpitSmtpPortMapped, ["security"] = "None", ["username"] = "",
            ["password"] = null, ["fromAddress"] = "muhasebe@ornek.test",
        };
        (await JsonAsync(await _api.PutAsync(token, "/api/v1/mail/settings", noUser), HttpStatusCode.OK))
            .GetProperty("hasPassword").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Ayar_dogrulamasi()
    {
        var (token, _) = await _fx.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");
        var bad = await _api.PutAsync(token, "/api/v1/mail/settings", new
        {
            host = "https://smtp.gmail.com", port = 70000, security = "StartTls", fromAddress = "adres-degil",
        });
        var errors = (await JsonAsync(bad, HttpStatusCode.BadRequest)).GetProperty("errors");
        errors.TryGetProperty("host", out _).Should().BeTrue();
        errors.TryGetProperty("port", out _).Should().BeTrue();
        errors.TryGetProperty("fromAddress", out _).Should().BeTrue();
    }

    [Fact]
    public async Task A_sirketi_B_sirketinin_ayarlarini_ve_gonderimlerini_goremez()
    {
        var tokenA = await ConfiguredCompanyAsync();
        var test = await _api.PostAsync(tokenA, "/api/v1/mail/settings/test", new
        {
            host = factory.MailpitHost, port = factory.MailpitSmtpPortMapped, security = "None", username = "muhasebe",
            fromAddress = "muhasebe@ornek.test", to = "ayse@firma.com",
        });
        test.StatusCode.Should().Be(HttpStatusCode.OK, await test.Content.ReadAsStringAsync(Ct));

        var (tokenB, _) = await _fx.CompanyAsync("bora@baska.com", "9876543217", "Başka Şirket");
        var settingsB = await JsonAsync(await _api.GetAsync(tokenB, "/api/v1/mail/settings"), HttpStatusCode.OK);
        settingsB.GetProperty("isConfigured").GetBoolean().Should().BeFalse();
        settingsB.GetProperty("host").GetString().Should().BeEmpty();
        settingsB.GetProperty("remainingToday").GetInt32().Should().Be(200);
        (await JsonAsync(await _api.GetAsync(tokenB, "/api/v1/mail/logs"), HttpStatusCode.OK))
            .GetProperty("totalCount").GetInt32().Should().Be(0);
        (await JsonAsync(await _api.GetAsync(tokenA, "/api/v1/mail/logs"), HttpStatusCode.OK))
            .GetProperty("totalCount").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task Test_maili_formdaki_ayarlarla_gider_hatada_422_ve_kayit()
    {
        var (token, _) = await _fx.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");

        var ok = await JsonAsync(await _api.PostAsync(token, "/api/v1/mail/settings/test", new
        {
            host = factory.MailpitHost, port = factory.MailpitSmtpPortMapped, security = "None",
            fromName = "Örnek Muhasebe", fromAddress = "muhasebe@ornek.test", to = "kontrol@ornek.test",
        }), HttpStatusCode.OK);
        ok.GetProperty("status").GetString().Should().Be("Sent");
        var message = await factory.Mailpit.WaitForMessageAsync("kontrol@ornek.test", Ct);
        message.Subject.Should().Be("Mürekkep test maili");
        message.Html.Should().Contain("Örnek Ticaret A.Ş.");

        // Dinlemeyen port: bağlantı hatası, kullanıcıya açıklama.
        var failed = await _api.PostAsync(token, "/api/v1/mail/settings/test", new
        {
            host = "127.0.0.1", port = 9, security = "None", fromAddress = "muhasebe@ornek.test", to = "kontrol@ornek.test",
        });
        var problem = await JsonAsync(failed, HttpStatusCode.UnprocessableEntity);
        problem.GetProperty("errorCode").GetString().Should().Be("MAIL_SEND_FAILED");
        problem.GetProperty("detail").GetString().Should().Contain("bağlanılamadı");

        var logs = (await JsonAsync(await _api.GetAsync(token, "/api/v1/mail/logs?status=Failed"), HttpStatusCode.OK)).GetProperty("items");
        logs.GetArrayLength().Should().Be(1);
        logs[0].GetProperty("kind").GetString().Should().Be("Test");
        logs[0].GetProperty("error").GetString().Should().Contain("127.0.0.1:9");
    }

    [Fact]
    public async Task Sablon_bilinmeyen_yer_tutucuyu_reddeder_html_temizlenir_varsayilana_doner()
    {
        var (token, _) = await _fx.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");

        var list = await JsonAsync(await _api.GetAsync(token, "/api/v1/mail/templates"), HttpStatusCode.OK);
        list.GetArrayLength().Should().Be(3);
        list.EnumerateArray().Should().OnlyContain(t => t.GetProperty("isDefault").GetBoolean());

        var unknown = await _api.PutAsync(token, "/api/v1/mail/templates/Invoice", new
        {
            subject = "{{FaturaNo}} {{Bakiye}}", body = "<p>{{CariUnvan}} {{Foo}}</p>",
        });
        var errors = (await JsonAsync(unknown, HttpStatusCode.BadRequest)).GetProperty("errors");
        errors.GetProperty("subject")[0].GetString().Should().Contain("{{Bakiye}}");
        errors.GetProperty("body")[0].GetString().Should().Contain("{{Foo}}");

        var saved = await JsonAsync(await _api.PutAsync(token, "/api/v1/mail/templates/Invoice", new
        {
            subject = "Fatura {{FaturaNo}}",
            body = "<p onclick=\"x()\">Sayın <strong>{{CariUnvan}}</strong><script>alert(1)</script> <a href=\"javascript:x()\">tık</a></p>",
        }), HttpStatusCode.OK);
        var body = saved.GetProperty("body").GetString()!;
        body.Should().Contain("<strong>{{CariUnvan}}</strong>").And.NotContain("script").And.NotContain("onclick").And.NotContain("javascript");
        saved.GetProperty("isDefault").GetBoolean().Should().BeFalse();

        var signature = await _api.PutAsync(token, "/api/v1/mail/templates/Signature", new { body = "<p>{{SirketUnvan}} {{FaturaNo}}</p>" });
        signature.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var reset = await JsonAsync(await _api.DeleteAsync(token, "/api/v1/mail/templates/Invoice"), HttpStatusCode.OK);
        reset.GetProperty("isDefault").GetBoolean().Should().BeTrue();
        reset.GetProperty("subject").GetString().Should().Be("{{FaturaNo}} numaralı faturanız");
    }

    [Fact]
    public async Task Resmi_PDF_olmayan_faturada_422_OFFICIAL_PDF_REQUIRED()
    {
        var token = await ConfiguredCompanyAsync();
        var (invoiceId, _) = await InvoiceAsync(token);

        var draft = await _api.GetAsync(token, $"/api/v1/invoices/{invoiceId}/mail-draft");
        draft.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await TestApi.ErrorCodeAsync(draft)).Should().Be("OFFICIAL_PDF_REQUIRED");

        var send = await _api.PostAsync(token, $"/api/v1/invoices/{invoiceId}/send-mail",
            new { to = new[] { "deniz@musteri.test" }, subject = "Fatura", body = "<p>Ek</p>" });
        send.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await TestApi.ErrorCodeAsync(send)).Should().Be("OFFICIAL_PDF_REQUIRED");
        (await factory.Mailpit.GetMessagesAsync(Ct)).Should().BeEmpty();
    }

    [Fact]
    public async Task Fatura_maili_imzali_gider_eki_resmi_PDFin_kendisi_logo_gomulu()
    {
        var token = await ConfiguredCompanyAsync();
        (await _api.PutFileAsync(token, "/api/v1/company/logo", Png, "logo.png")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await _api.PutAsync(token, "/api/v1/mail/templates/Signature", new { body = "<p>{{SirketLogo}}<br>Saygılarımızla, {{SirketUnvan}}</p>" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        var (invoiceId, _) = await InvoiceAsync(token, cariTitle: "Deniz <script>alert(1)</script> Gıda");
        var pdf = FakePdf();
        (await _api.PutFileAsync(token, $"/api/v1/invoices/{invoiceId}/official-pdf", pdf, "SAT2026-0042.pdf")).StatusCode.Should().Be(HttpStatusCode.OK);

        var draft = await JsonAsync(await _api.GetAsync(token, $"/api/v1/invoices/{invoiceId}/mail-draft"), HttpStatusCode.OK);
        draft.GetProperty("to").EnumerateArray().Select(t => t.GetString()).Should().Equal("deniz@musteri.test");
        draft.GetProperty("subject").GetString().Should().Be("SAT2026-0042 numaralı faturanız");
        draft.GetProperty("attachmentName").GetString().Should().Be("SAT2026-0042.pdf");
        draft.GetProperty("isConfigured").GetBoolean().Should().BeTrue();
        var draftBody = draft.GetProperty("body").GetString()!;
        draftBody.Should().Contain("Deniz &lt;script&gt;alert(1)&lt;/script&gt; Gıda").And.NotContain("<script>");
        draftBody.Should().Contain("10.12.2026").And.Contain("1.200,00 ₺").And.Contain("09.01.2027").And.Contain("{{SirketLogo}}");

        var sent = await JsonAsync(await _api.PostAsync(token, $"/api/v1/invoices/{invoiceId}/send-mail", new
        {
            to = new[] { "deniz@musteri.test", "muhasebe@musteri.test" },
            subject = draft.GetProperty("subject").GetString(),
            body = draftBody + "<p>Ek not: {{GenelToplam}}</p>",
            bccSelf = true,
        }), HttpStatusCode.Accepted);
        sent.GetProperty("status").GetString().Should().Be("Sent");
        sent.GetProperty("invoiceNo").GetString().Should().Be("SAT2026-0042");

        var message = await factory.Mailpit.WaitForMessageAsync("deniz@musteri.test", Ct);
        var detail = await factory.Mailpit.GetDetailAsync(message.Id, Ct);
        detail.Subject.Should().Be("SAT2026-0042 numaralı faturanız");
        detail.To.Should().Equal("deniz@musteri.test", "muhasebe@musteri.test");
        detail.Bcc.Should().Equal("muhasebe@ornek.test");
        detail.FromAddress.Should().Be("muhasebe@ornek.test");
        detail.Html.Should().Contain("Saygılarımızla, Örnek Ticaret A.Ş.").And.Contain("Ek not: 1.200,00 ₺")
            .And.Contain("cid:sirket-logo").And.NotContain("{{").And.NotContain("<script>");
        detail.Inline.Should().ContainSingle(p => p.ContentType == "image/png");

        var attachment = detail.Attachments.Should().ContainSingle().Subject;
        attachment.FileName.Should().Be("SAT2026-0042.pdf");
        (await factory.Mailpit.DownloadPartAsync(message.Id, attachment.PartId, Ct)).Should().Equal(pdf);

        var history = (await JsonAsync(await _api.GetAsync(token, $"/api/v1/mail/logs?invoiceId={invoiceId}"), HttpStatusCode.OK))
            .GetProperty("items");
        history.GetArrayLength().Should().Be(1);
        history[0].GetProperty("bccSelf").GetBoolean().Should().BeTrue();
        history[0].GetProperty("sentAt").ValueKind.Should().Be(JsonValueKind.String);
    }

    [Fact]
    public async Task Ekstre_maili_ekstre_PDFi_ekli()
    {
        var token = await ConfiguredCompanyAsync();
        var (_, cariId) = await InvoiceAsync(token);

        var draft = await JsonAsync(await _api.GetAsync(token, $"/api/v1/cariler/{cariId}/statement/mail-draft?year=2026"), HttpStatusCode.OK);
        draft.GetProperty("subject").GetString().Should().Be("2026 yılı cari hesap ekstreniz");
        draft.GetProperty("body").GetString().Should().Contain("1.200,00 ₺ (B)");
        var attachmentName = draft.GetProperty("attachmentName").GetString()!;
        attachmentName.Should().StartWith("Ekstre-2026-").And.EndWith(".pdf");

        var sent = await JsonAsync(await _api.PostAsync(token, $"/api/v1/cariler/{cariId}/statement/send-mail", new
        {
            year = 2026, to = new[] { "deniz@musteri.test" }, subject = draft.GetProperty("subject").GetString(),
            body = draft.GetProperty("body").GetString(),
        }), HttpStatusCode.Accepted);
        sent.GetProperty("status").GetString().Should().Be("Sent");
        sent.GetProperty("year").GetInt32().Should().Be(2026);

        var message = await factory.Mailpit.WaitForMessageAsync("deniz@musteri.test", Ct);
        var detail = await factory.Mailpit.GetDetailAsync(message.Id, Ct);
        detail.Bcc.Should().BeEmpty();
        detail.Html.Should().Contain("Saygılarımızla");
        var attachment = detail.Attachments.Should().ContainSingle().Subject;
        attachment.FileName.Should().Be(attachmentName);
        attachment.ContentType.Should().Be("application/pdf");
        var bytes = await factory.Mailpit.DownloadPartAsync(message.Id, attachment.PartId, Ct);
        Encoding.ASCII.GetString(bytes, 0, 5).Should().Be("%PDF-");
    }

    [Fact]
    public async Task Hatali_SMTP_ayarinda_gonderim_kaydi_hata_ile_biter()
    {
        var (token, _) = await _fx.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");
        var put = await _api.PutAsync(token, "/api/v1/mail/settings", new
        {
            host = "127.0.0.1", port = 9, security = "None", fromAddress = "muhasebe@ornek.test",
        });
        put.StatusCode.Should().Be(HttpStatusCode.OK);
        var (invoiceId, _) = await InvoiceAsync(token);
        await _api.PutFileAsync(token, $"/api/v1/invoices/{invoiceId}/official-pdf", FakePdf(), "f.pdf");

        var log = await JsonAsync(await _api.PostAsync(token, $"/api/v1/invoices/{invoiceId}/send-mail",
            new { to = new[] { "deniz@musteri.test" }, subject = "Fatura", body = "<p>Ek</p>" }), HttpStatusCode.Accepted);

        // Testte işler beklemeden art arda denenir: geçici bağlantı hatası → 3 deneme → Başarısız.
        log.GetProperty("status").GetString().Should().Be("Failed");
        log.GetProperty("attempts").GetInt32().Should().Be(3);
        log.GetProperty("error").GetString().Should().Contain("bağlanılamadı");
    }

    [Fact]
    public async Task Gonderim_dogrulamasi_alici_ve_bilinmeyen_yer_tutucu()
    {
        var token = await ConfiguredCompanyAsync();
        var (invoiceId, _) = await InvoiceAsync(token);
        await _api.PutFileAsync(token, $"/api/v1/invoices/{invoiceId}/official-pdf", FakePdf(), "f.pdf");

        var noTo = await _api.PostAsync(token, $"/api/v1/invoices/{invoiceId}/send-mail", new { to = Array.Empty<string>(), subject = "F", body = "<p>x</p>" });
        (await JsonAsync(noTo, HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("to", out _).Should().BeTrue();

        var badTo = await _api.PostAsync(token, $"/api/v1/invoices/{invoiceId}/send-mail", new { to = new[] { "adres-degil" }, subject = "F", body = "<p>x</p>" });
        badTo.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var unknown = await _api.PostAsync(token, $"/api/v1/invoices/{invoiceId}/send-mail",
            new { to = new[] { "a@b.test" }, subject = "F {{Yil}}", body = "<p>{{Bilinmeyen}}</p>" });
        var errors = (await JsonAsync(unknown, HttpStatusCode.BadRequest)).GetProperty("errors");
        errors.GetProperty("subject")[0].GetString().Should().Contain("{{Yil}}");
        errors.GetProperty("body")[0].GetString().Should().Contain("{{Bilinmeyen}}");
    }

    [Fact]
    public async Task Ayar_yoksa_gonderim_422_MAIL_SETTINGS_REQUIRED()
    {
        var (token, _) = await _fx.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");
        var (invoiceId, _) = await InvoiceAsync(token);
        await _api.PutFileAsync(token, $"/api/v1/invoices/{invoiceId}/official-pdf", FakePdf(), "f.pdf");

        (await JsonAsync(await _api.GetAsync(token, $"/api/v1/invoices/{invoiceId}/mail-draft"), HttpStatusCode.OK))
            .GetProperty("isConfigured").GetBoolean().Should().BeFalse();
        var send = await _api.PostAsync(token, $"/api/v1/invoices/{invoiceId}/send-mail",
            new { to = new[] { "a@b.test" }, subject = "F", body = "<p>x</p>" });
        send.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await TestApi.ErrorCodeAsync(send)).Should().Be("MAIL_SETTINGS_REQUIRED");
    }

    [Fact]
    public async Task Gunluk_sinir_200_mail()
    {
        var (token, companyId) = await _fx.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");
        await _api.PutAsync(token, "/api/v1/mail/settings", Smtp());
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.MailLogs.AddRange(Enumerable.Range(0, 199).Select(i => new MailLog
            {
                Id = Guid.NewGuid(), CompanyId = companyId, Kind = MailKind.Test, Status = MailStatus.Sent,
                Recipients = "x@y.test", Subject = "s", Body = "b",
            }));
            await db.SaveChangesAsync(Ct);
        }

        object Test() => new
        {
            host = factory.MailpitHost, port = factory.MailpitSmtpPortMapped, security = "None",
            fromAddress = "muhasebe@ornek.test", to = "kontrol@ornek.test",
        };
        (await _api.PostAsync(token, "/api/v1/mail/settings/test", Test())).StatusCode.Should().Be(HttpStatusCode.OK);
        (await JsonAsync(await _api.GetAsync(token, "/api/v1/mail/settings"), HttpStatusCode.OK))
            .GetProperty("remainingToday").GetInt32().Should().Be(0);

        var blocked = await _api.PostAsync(token, "/api/v1/mail/settings/test", Test());
        blocked.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await TestApi.ErrorCodeAsync(blocked)).Should().Be("MAIL_DAILY_LIMIT");
    }

    [Fact]
    public async Task Yetkisiz_ve_SystemAdmin_erisemez()
    {
        (await _api.GetAsync(null, "/api/v1/mail/settings")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var admin = await _api.LoginAdminAsync();
        (await _api.GetAsync(admin.AccessToken, "/api/v1/mail/settings")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
