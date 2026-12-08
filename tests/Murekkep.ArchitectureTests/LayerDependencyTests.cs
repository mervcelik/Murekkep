using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using NetArchTest.Rules;

namespace Murekkep.ArchitectureTests;

/// <summary>Derlenmiş kodda tip düzeyinde katman kuralları (NetArchTest).</summary>
public sealed class LayerDependencyTests
{
    private static readonly Assembly CoreDomain = typeof(Core.Domain.Entities.IAuditable).Assembly;
    private static readonly Assembly CoreCrossCutting = typeof(Core.CrossCuttingConcerns.Exceptions.AppException).Assembly;
    private static readonly Assembly CorePersistence = typeof(Core.Persistence.Paging.IPaginate<>).Assembly;
    private static readonly Assembly CoreApplication = typeof(Core.Application.Rules.BaseBusinessRules).Assembly;
    private static readonly Assembly CoreSecurity = typeof(Core.Security.JWT.TokenOptions).Assembly;
    private static readonly Assembly CoreMailing = typeof(Core.Mailing.IMailService).Assembly;

    private static readonly Assembly Domain = typeof(Murekkep.Domain.Common.ITenantEntity).Assembly;
    private static readonly Assembly Application = typeof(Murekkep.Application.ApplicationServiceRegistration).Assembly;
    private static readonly Assembly Persistence = typeof(Murekkep.Persistence.PersistenceServiceRegistration).Assembly;
    private static readonly Assembly Infrastructure = typeof(Murekkep.Infrastructure.InfrastructureServiceRegistration).Assembly;
    private static readonly Assembly WebApi = typeof(Program).Assembly;

    private static readonly Assembly[] CoreAssemblies =
        [CoreDomain, CoreCrossCutting, CorePersistence, CoreApplication, CoreSecurity, CoreMailing];

    public static TheoryData<string> CoreAssemblyNames() => new(CoreAssemblies.Select(a => a.GetName().Name!));

    private static void ShouldNotDependOn(Assembly assembly, params string[] forbidden)
    {
        var result = Types.InAssembly(assembly).ShouldNot().HaveDependencyOnAny(forbidden).GetResult();

        result.IsSuccessful.Should().BeTrue(
            $"{assembly.GetName().Name} şu tiplerde yasak bağımlılık içeriyor: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Theory]
    [MemberData(nameof(CoreAssemblyNames))]
    public void Core_projeleri_Murekkep_kodunu_kullanmaz(string assemblyName)
    {
        ShouldNotDependOn(CoreAssemblies.Single(a => a.GetName().Name == assemblyName), "Murekkep");
    }

    [Fact]
    public void Core_Domain_hicbir_seye_bagimli_degildir()
    {
        ShouldNotDependOn(CoreDomain, "Core.Application", "Core.Persistence", "Core.CrossCuttingConcerns",
            "Core.Security", "Core.Mailing", "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore");
    }

    [Fact]
    public void Core_CrossCuttingConcerns_diger_Core_projelerine_bagimli_degildir()
    {
        ShouldNotDependOn(CoreCrossCutting, "Core.Domain", "Core.Application", "Core.Persistence",
            "Core.Security", "Core.Mailing", "Microsoft.EntityFrameworkCore");
    }

    [Fact]
    public void Core_Persistence_sadece_Core_Domaine_bagimlidir()
    {
        ShouldNotDependOn(CorePersistence, "Core.Application", "Core.CrossCuttingConcerns", "Core.Security",
            "Core.Mailing", "Microsoft.AspNetCore");
    }

    [Fact]
    public void Core_Application_guvenlik_ve_mail_katmanlarina_bagimli_degildir()
    {
        ShouldNotDependOn(CoreApplication, "Core.Security", "Core.Mailing", "Microsoft.AspNetCore");
    }

    [Fact]
    public void Core_Security_ve_Core_Mailing_veri_katmanlarina_bagimli_degildir()
    {
        ShouldNotDependOn(CoreSecurity, "Core.Domain", "Core.Application", "Core.Persistence", "Microsoft.EntityFrameworkCore");
        ShouldNotDependOn(CoreMailing, "Core.Domain", "Core.Application", "Core.Persistence", "Microsoft.EntityFrameworkCore");
    }

    [Fact]
    public void Core_Security_izin_matrisi_icermez()
    {
        Types.InAssembly(CoreSecurity).That().HaveNameMatching("OperationClaim").GetTypes()
            .Should().BeEmpty("izin matrisi istenmedi (K-032)");
    }

    [Fact]
    public void Domain_EF_Core_ve_dis_katmanlara_bagimli_degildir()
    {
        ShouldNotDependOn(Domain, "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore",
            "Murekkep.Application", "Murekkep.Persistence", "Murekkep.Infrastructure", "Murekkep.WebAPI",
            "Core.Persistence", "Core.Application");
    }

    [Fact]
    public void Application_Persistence_Infrastructure_ve_WebAPIye_bagimli_degildir()
    {
        ShouldNotDependOn(Application, "Murekkep.Persistence", "Murekkep.Infrastructure", "Murekkep.WebAPI",
            "Microsoft.AspNetCore");
    }

    [Fact]
    public void Persistence_Infrastructure_ve_WebAPIye_bagimli_degildir()
    {
        ShouldNotDependOn(Persistence, "Murekkep.Infrastructure", "Murekkep.WebAPI");
    }

    [Fact]
    public void Infrastructure_Persistence_ve_WebAPIye_bagimli_degildir()
    {
        ShouldNotDependOn(Infrastructure, "Murekkep.Persistence", "Murekkep.WebAPI");
    }

    [Fact]
    public void Controllerlar_Persistence_ve_Infrastructure_siniflarini_dogrudan_kullanmaz()
    {
        var result = Types.InAssembly(WebApi)
            .That().Inherit(typeof(ControllerBase))
            .ShouldNot().HaveDependencyOnAny("Murekkep.Persistence", "Murekkep.Infrastructure", "Microsoft.EntityFrameworkCore")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Handlerlar_DbContext_kullanmaz()
    {
        ShouldNotDependOn(Application, "Microsoft.EntityFrameworkCore.DbContext");
    }
}
