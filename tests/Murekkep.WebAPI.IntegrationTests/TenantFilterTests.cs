using Core.CrossCuttingConcerns.Exceptions;
using Core.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Domain.Common;
using Murekkep.Persistence.Contexts;
using Murekkep.Persistence.Interceptors;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>
/// Kiracı altyapısı (02-MIMARI.md §4): global filtre ve TenantInterceptor. Faz 1'de kiracı entity'si
/// olmadığı için yalnızca bu testte tanımlı bir entity ile, gerçek SQL Server'da ayrı bir veritabanında denenir.
/// </summary>
public sealed class TenantFilterTests(ApiFactory factory) : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly Guid CompanyA = Guid.NewGuid();
    private static readonly Guid CompanyB = Guid.NewGuid();

    public sealed class Note : Entity<Guid>, ITenantEntity
    {
        public Guid CompanyId { get; set; }
        public string Text { get; set; } = string.Empty;
    }

    private sealed class FakeUser(Guid? companyId, bool authenticated = true) : ICurrentUser
    {
        public bool IsAuthenticated => authenticated;
        public Guid? UserId => authenticated ? Guid.NewGuid() : null;
        public Guid? CompanyId => companyId;
        public string? Role => null;
    }

    private sealed class TenantTestDbContext(DbContextOptions<AppDbContext> options, ICurrentUser user) : AppDbContext(options, user)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Note>().ToTable("TenantTestNotes");
            base.OnModelCreating(modelBuilder);
        }
    }

    private string ConnectionString => new SqlConnectionStringBuilder(factory.ConnectionString) { InitialCatalog = "Murekkep_TenantTest" }.ConnectionString;

    private TenantTestDbContext Context(ICurrentUser user) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(ConnectionString)
            .AddInterceptors(new TenantInterceptor(user))
            .Options, user);

    public async ValueTask InitializeAsync()
    {
        await using var context = Context(new FakeUser(null, authenticated: false));
        await context.Database.EnsureDeletedAsync(Ct);
        await context.Database.EnsureCreatedAsync(Ct);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Yeni_kayda_sirket_tokendan_atanir_ve_her_sirket_sadece_kendi_kaydini_gorur()
    {
        await using (var a = Context(new FakeUser(CompanyA)))
        {
            // İstemciden B gelse bile token'daki A yazılır.
            a.Add(new Note { Id = Guid.NewGuid(), CompanyId = CompanyB, Text = "A'nın notu" });
            await a.SaveChangesAsync(Ct);
        }

        await using (var b = Context(new FakeUser(CompanyB)))
        {
            b.Add(new Note { Id = Guid.NewGuid(), Text = "B'nin notu" });
            await b.SaveChangesAsync(Ct);
        }

        await using (var a = Context(new FakeUser(CompanyA)))
            (await a.Set<Note>().Select(n => n.Text).ToListAsync(Ct)).Should().Equal("A'nın notu");

        await using (var b = Context(new FakeUser(CompanyB)))
            (await b.Set<Note>().Select(n => n.Text).ToListAsync(Ct)).Should().Equal("B'nin notu");

        // Şirketsiz oturum (SystemAdmin) hiçbir kiracı kaydını görmez.
        await using (var admin = Context(new FakeUser(null)))
            (await admin.Set<Note>().CountAsync(Ct)).Should().Be(0);
    }

    [Fact]
    public async Task Kaydin_sirketi_degistirilemez()
    {
        var id = Guid.NewGuid();
        await using (var a = Context(new FakeUser(CompanyA)))
        {
            a.Add(new Note { Id = id, Text = "not" });
            await a.SaveChangesAsync(Ct);
        }

        await using var again = Context(new FakeUser(CompanyA));
        var note = await again.Set<Note>().SingleAsync(n => n.Id == id, Ct);
        note.CompanyId = CompanyB;

        var act = () => again.SaveChangesAsync(Ct);
        (await act.Should().ThrowAsync<AuthorizationException>()).Which.ErrorCode.Should().Be(TenantInterceptor.TenantChangeErrorCode);
    }

    [Fact]
    public async Task Sirketsiz_oturum_kiraci_kaydi_olusturamaz()
    {
        await using var admin = Context(new FakeUser(null));
        admin.Add(new Note { Id = Guid.NewGuid(), CompanyId = CompanyA, Text = "x" });

        var act = () => admin.SaveChangesAsync(Ct);
        await act.Should().ThrowAsync<AuthorizationException>();
    }

    [Fact]
    public async Task Kullanicisiz_baglamda_kiraci_acikca_verilirse_kayit_olusur()
    {
        await using (var job = Context(new FakeUser(null, authenticated: false)))
        {
            job.Add(new Note { Id = Guid.NewGuid(), CompanyId = CompanyA, Text = "iş" });
            await job.SaveChangesAsync(Ct);
        }

        await using var a = Context(new FakeUser(CompanyA));
        (await a.Set<Note>().CountAsync(Ct)).Should().Be(1);
    }
}
