using System.Linq.Expressions;
using Core.CrossCuttingConcerns.Exceptions;
using Core.Security.Hashing;
using Core.Security.JWT;
using Core.Security.Tokens;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Murekkep.Application.Features.Auth.Commands.Refresh;
using Murekkep.Application.Features.Auth.Constants;
using Murekkep.Application.Features.Auth.Rules;
using Murekkep.Application.Features.Auth.Services;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;
using NSubstitute;

namespace Murekkep.Application.UnitTests.Features;

/// <summary>Refresh token rotasyonu ve tekrar kullanım tespiti (02-MIMARI.md §3).</summary>
public sealed class RefreshSessionTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero));
    private readonly IRefreshTokenRepository _refreshTokens = Substitute.For<IRefreshTokenRepository>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly ICompanyRepository _companies = Substitute.For<ICompanyRepository>();
    private readonly IAccessTokenService _accessTokens = Substitute.For<IAccessTokenService>();
    private readonly Company _company = new() { Id = Guid.NewGuid(), Title = "Firma", IsActive = true };
    private readonly User _user;
    private const string RawToken = "ham-refresh-token";

    public RefreshSessionTests()
    {
        _user = User.CreateCompanyUser(_company.Id, "Ayşe", "ayse@test.com", "hash");
        _accessTokens.Create(Arg.Any<User>()).Returns(new AccessToken("jwt", _time.GetUtcNow().UtcDateTime.AddMinutes(15)));
        _users.GetAsync(Arg.Any<Expression<Func<User, bool>>>(), Arg.Any<Func<IQueryable<User>, IIncludableQueryable<User, object>>?>(),
                Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(_ => _user);
        _companies.GetAsync(Arg.Any<Expression<Func<Company, bool>>>(), Arg.Any<Func<IQueryable<Company>, IIncludableQueryable<Company, object>>?>(),
                Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(_ => _company);
        _refreshTokens.TryMarkRotatedAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(true);
    }

    private RefreshToken StoredToken(Action<RefreshToken>? configure = null)
    {
        var token = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = _user.Id,
            TokenHash = SecureToken.Hash(RawToken),
            FamilyId = Guid.NewGuid(),
            ExpiresAt = _time.GetUtcNow().UtcDateTime.AddDays(3),
            ClientType = ClientType.Web,
            IsPersistent = true,
        };
        configure?.Invoke(token);
        _refreshTokens.GetAsync(Arg.Any<Expression<Func<RefreshToken, bool>>>(),
                Arg.Any<Func<IQueryable<RefreshToken>, IIncludableQueryable<RefreshToken, object>>?>(),
                Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(token);
        return token;
    }

    private RefreshSessionCommand.Handler Handler()
    {
        var options = Options.Create(new TokenOptions { RefreshTokenExpirationDays = 14 });
        var requestInfo = Substitute.For<IRequestInfo>();
        var issuer = new AuthSessionIssuer(_refreshTokens, _accessTokens, requestInfo, options, _time);
        var rules = new AuthBusinessRules(Substitute.For<IPasswordHasher>(), _companies);
        return new RefreshSessionCommand.Handler(_refreshTokens, _users, rules, issuer, _time, NullLogger<RefreshSessionCommand>.Instance);
    }

    [Fact]
    public async Task Beni_hatirla_isaretsiz_oturumda_bitis_rotasyonla_uzamaz()
    {
        var stored = StoredToken(t =>
        {
            t.IsPersistent = false;
            t.ExpiresAt = _time.GetUtcNow().UtcDateTime.AddHours(5);
        });

        var result = await Handler().Handle(new RefreshSessionCommand(RawToken), TestContext.Current.CancellationToken);

        result.IsPersistent.Should().BeFalse();
        result.RefreshTokenExpiresAt.Should().Be(stored.ExpiresAt, "K-063: işaretsiz oturumun bitişi sabittir");
        await _refreshTokens.Received(1).AddAsync(Arg.Is<RefreshToken>(t => !t.IsPersistent && t.ExpiresAt == stored.ExpiresAt),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Mobil_istemcide_oturum_her_zaman_kalicidir()
    {
        StoredToken(t => t.IsPersistent = false);

        var result = await Handler().Handle(new RefreshSessionCommand(RawToken, ClientType.Mobile), TestContext.Current.CancellationToken);

        result.IsPersistent.Should().BeTrue();
        result.RefreshTokenExpiresAt.Should().Be(_time.GetUtcNow().UtcDateTime.AddDays(14));
    }

    [Fact]
    public async Task Gecerli_token_dondurulur_ve_ayni_aileden_yeni_token_verilir()
    {
        var stored = StoredToken();

        var result = await Handler().Handle(new RefreshSessionCommand(RawToken), TestContext.Current.CancellationToken);

        result.RefreshToken.Should().NotBe(RawToken);
        result.AccessToken.Should().Be("jwt");
        result.RefreshTokenExpiresAt.Should().Be(_time.GetUtcNow().UtcDateTime.AddDays(14), "kayan 14 günlük ömür");

        await _refreshTokens.Received(1).AddAsync(Arg.Is<RefreshToken>(t =>
            t.FamilyId == stored.FamilyId && t.UserId == _user.Id && t.TokenHash == SecureToken.Hash(result.RefreshToken)),
            Arg.Any<CancellationToken>());
        // Eski token, yenisinin kimliğiyle "değiştirildi" olarak işaretlenir.
        await _refreshTokens.Received(1).TryMarkRotatedAsync(stored.Id,
            Arg.Is<Guid>(id => id != Guid.Empty), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
        await _refreshTokens.DidNotReceiveWithAnyArgs().RevokeFamilyAsync(default, default, default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Daha_once_kullanilmis_token_tum_aileyi_iptal_eder()
    {
        var stored = StoredToken(t =>
        {
            t.RevokedAt = _time.GetUtcNow().UtcDateTime.AddMinutes(-5);
            t.ReplacedById = Guid.NewGuid();
        });

        var act = () => Handler().Handle(new RefreshSessionCommand(RawToken), TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<UnauthorizedException>()).Which.ErrorCode.Should().Be(AuthErrors.RefreshTokenReused);
        await _refreshTokens.Received(1).RevokeFamilyAsync(stored.FamilyId, Arg.Any<DateTime>(),
            RefreshTokenRevokeReasons.ReuseDetected, Arg.Any<CancellationToken>());
        await _refreshTokens.DidNotReceiveWithAnyArgs().AddAsync(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Suresi_dolmus_token_reddedilir()
    {
        StoredToken(t => t.ExpiresAt = _time.GetUtcNow().UtcDateTime.AddSeconds(-1));

        var act = () => Handler().Handle(new RefreshSessionCommand(RawToken), TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<UnauthorizedException>()).Which.ErrorCode.Should().Be(AuthErrors.InvalidRefreshToken);
        await _refreshTokens.DidNotReceiveWithAnyArgs().AddAsync(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Ayni_anda_baska_yenileme_kazandiysa_yeni_token_verilmez()
    {
        StoredToken();
        _refreshTokens.TryMarkRotatedAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(false);

        var act = () => Handler().Handle(new RefreshSessionCommand(RawToken), TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<UnauthorizedException>();
        await _refreshTokens.DidNotReceiveWithAnyArgs().AddAsync(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Pasif_kullanicinin_tokeni_yenilenmez()
    {
        StoredToken();
        _user.Deactivate();

        var act = () => Handler().Handle(new RefreshSessionCommand(RawToken), TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<UnauthorizedException>()).Which.ErrorCode.Should().Be(AuthErrors.UserInactive);
    }

    [Fact]
    public async Task Pasif_sirketin_kullanicisinin_tokeni_yenilenmez()
    {
        StoredToken();
        _company.IsActive = false;

        var act = () => Handler().Handle(new RefreshSessionCommand(RawToken), TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<UnauthorizedException>()).Which.ErrorCode.Should().Be(AuthErrors.CompanyInactive);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("bilinmeyen")]
    public async Task Eksik_veya_bilinmeyen_token_reddedilir(string? token)
    {
        var act = () => Handler().Handle(new RefreshSessionCommand(token), TestContext.Current.CancellationToken);
        await act.Should().ThrowAsync<UnauthorizedException>();
    }
}
