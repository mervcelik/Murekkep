using System.Xml.Linq;

namespace Murekkep.ArchitectureTests;

/// <summary>
/// 02-MIMARI.md §2.3 tablosu, proje dosyalarındaki ProjectReference'larla birebir doğrulanır.
/// Derleyici kullanılmayan referansları derlenmiş dosyadan sildiği için kaynak, .csproj dosyalarıdır.
/// </summary>
public sealed class ProjectReferenceTests
{
    private static readonly Dictionary<string, string[]> Allowed = new(StringComparer.Ordinal)
    {
        ["Core.Domain"] = [],
        ["Core.CrossCuttingConcerns"] = [],
        ["Core.Persistence"] = ["Core.Domain"],
        ["Core.Application"] = ["Core.CrossCuttingConcerns", "Core.Persistence"],
        ["Core.Security"] = ["Core.CrossCuttingConcerns"],
        ["Core.Mailing"] = ["Core.CrossCuttingConcerns"],
        ["Murekkep.Domain"] = ["Core.Domain"],
        ["Murekkep.Application"] =
        [
            "Murekkep.Domain", "Core.Domain", "Core.Application", "Core.CrossCuttingConcerns",
            "Core.Persistence", "Core.Security", "Core.Mailing",
        ],
        ["Murekkep.Persistence"] = ["Murekkep.Application", "Murekkep.Domain", "Core.Persistence", "Core.Domain"],
        ["Murekkep.Infrastructure"] =
        [
            "Murekkep.Application", "Murekkep.Domain", "Core.Domain", "Core.Application",
            "Core.CrossCuttingConcerns", "Core.Persistence", "Core.Security", "Core.Mailing",
        ],
        ["Murekkep.WebAPI"] =
        [
            "Murekkep.Application", "Murekkep.Domain", "Murekkep.Persistence", "Murekkep.Infrastructure",
            "Core.Domain", "Core.Application", "Core.CrossCuttingConcerns", "Core.Persistence",
            "Core.Security", "Core.Mailing",
        ],
    };

    public static TheoryData<string> Projects() => new(Allowed.Keys);

    [Theory]
    [MemberData(nameof(Projects))]
    public void Proje_sadece_izin_verilen_projelere_referans_verir(string project)
    {
        var references = ReadProjectReferences(project);

        references.Should().BeSubsetOf(Allowed[project],
            $"{project} için izin verilenler: {string.Join(", ", Allowed[project])}");
    }

    [Fact]
    public void Hicbir_Core_projesi_Murekkep_projesine_referans_vermez()
    {
        foreach (var project in Allowed.Keys.Where(p => p.StartsWith("Core.", StringComparison.Ordinal)))
            ReadProjectReferences(project).Should().NotContain(r => r.StartsWith("Murekkep.", StringComparison.Ordinal), project);
    }

    [Fact]
    public void Tum_kaynak_projeler_tabloda_tanimli()
    {
        var all = Directory.GetFiles(Path.Combine(RepoRoot, "src"), "*.csproj", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension);

        all.Should().BeEquivalentTo(Allowed.Keys, "yeni proje eklendiyse §2.3 tablosuna ve bu teste eklenmeli");
    }

    private static List<string> ReadProjectReferences(string project)
    {
        var path = Directory.GetFiles(Path.Combine(RepoRoot, "src"), $"{project}.csproj", SearchOption.AllDirectories).Single();
        return XDocument.Load(path)
            .Descendants("ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(e.Attribute("Include")!.Value.Replace('\\', '/')))
            .ToList();
    }

    private static string RepoRoot
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Murekkep.slnx")))
                dir = dir.Parent;
            return dir?.FullName ?? throw new InvalidOperationException("Depo kökü (Murekkep.slnx) bulunamadı.");
        }
    }
}
