using Core.Persistence.Dynamic;

namespace Core.UnitTests.Persistence;

public sealed class DynamicQueryTests
{
    private static readonly Guid CategoryA = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static IQueryable<Product> Products() => new List<Product>
    {
        new() { Name = "Çimento 50 kg", Quantity = 10, Kind = ProductKind.Goods, ValidUntil = new DateOnly(2026, 12, 31), CategoryId = CategoryA },
        new() { Name = "Nakliye", Quantity = 1, Kind = ProductKind.Service, Note = "Şehir içi" },
        new() { Name = "Kum", Quantity = 30, Kind = ProductKind.Goods, ValidUntil = new DateOnly(2027, 1, 15) },
        new() { Name = "Montaj", Quantity = 3, Kind = ProductKind.Service, CategoryId = CategoryA },
    }.AsQueryable();

    private static List<string> Names(IQueryable<Product> query) => query.Select(p => p.Name).ToList();

    private static IQueryable<Product> Apply(Filter? filter, params Sort[] sort) =>
        Products().ToDynamic(new DynamicQuery { Filter = filter, Sort = sort });

    [Fact]
    public void Eq_tamsayi_alanini_filtreler()
    {
        Names(Apply(new Filter { Field = "Quantity", Value = "30" })).Should().Equal("Kum");
    }

    [Fact]
    public void Alan_adi_buyuk_kucuk_harf_duyarsizdir()
    {
        Names(Apply(new Filter { Field = "quantity", Operator = FilterOperator.Lt, Value = "3" })).Should().Equal("Nakliye");
    }

    [Theory]
    [InlineData(FilterOperator.Neq, "10", new[] { "Nakliye", "Kum", "Montaj" })]
    [InlineData(FilterOperator.Lte, "3", new[] { "Nakliye", "Montaj" })]
    [InlineData(FilterOperator.Gte, "10", new[] { "Çimento 50 kg", "Kum" })]
    [InlineData(FilterOperator.Gt, "10", new[] { "Kum" })]
    public void Karsilastirma_operatorleri(FilterOperator op, string value, string[] expected)
    {
        Names(Apply(new Filter { Field = "Quantity", Operator = op, Value = value })).Should().Equal(expected);
    }

    [Theory]
    [InlineData(FilterOperator.Contains, "kg", new[] { "Çimento 50 kg" })]
    [InlineData(FilterOperator.StartsWith, "M", new[] { "Montaj" })]
    [InlineData(FilterOperator.EndsWith, "ye", new[] { "Nakliye" })]
    public void Metin_operatorleri(FilterOperator op, string value, string[] expected)
    {
        Names(Apply(new Filter { Field = "Name", Operator = op, Value = value })).Should().Equal(expected);
    }

    [Fact]
    public void Contains_null_metin_alaninda_hata_vermez()
    {
        Names(Apply(new Filter { Field = "Note", Operator = FilterOperator.Contains, Value = "Şehir" }))
            .Should().Equal("Nakliye");
    }

    [Fact]
    public void IsNull_ve_IsNotNull()
    {
        Names(Apply(new Filter { Field = "ValidUntil", Operator = FilterOperator.IsNull }))
            .Should().Equal("Nakliye", "Montaj");
        Names(Apply(new Filter { Field = "CategoryId", Operator = FilterOperator.IsNotNull }))
            .Should().Equal("Çimento 50 kg", "Montaj");
    }

    [Fact]
    public void Enum_Guid_ve_DateOnly_degerleri_donusturulur()
    {
        Names(Apply(new Filter { Field = "Kind", Value = "service" })).Should().Equal("Nakliye", "Montaj");
        Names(Apply(new Filter { Field = "CategoryId", Value = CategoryA.ToString() })).Should().Equal("Çimento 50 kg", "Montaj");
        Names(Apply(new Filter { Field = "ValidUntil", Operator = FilterOperator.Gt, Value = "2026-12-31" })).Should().Equal("Kum");
    }

    [Fact]
    public void Alt_filtreler_And_ve_Or_ile_birlesir()
    {
        var goodsOverTen = new Filter
        {
            Logic = FilterLogic.And,
            Filters =
            [
                new Filter { Field = "Kind", Value = "Goods" },
                new Filter { Field = "Quantity", Operator = FilterOperator.Gt, Value = "10" },
            ],
        };
        Names(Apply(goodsOverTen)).Should().Equal("Kum");

        var nakliyeOrMontaj = new Filter
        {
            Field = "Name",
            Value = "Nakliye",
            Logic = FilterLogic.Or,
            Filters = [new Filter { Field = "Name", Value = "Montaj" }],
        };
        Names(Apply(nakliyeOrMontaj)).Should().Equal("Nakliye", "Montaj");
    }

    [Fact]
    public void Coklu_siralama_uygulanir()
    {
        var result = Apply(null, new Sort("Kind"), new Sort("Quantity", SortDirection.Desc));

        Names(result).Should().Equal("Kum", "Çimento 50 kg", "Montaj", "Nakliye");
    }

    [Fact]
    public void Ic_ice_alan_yolu_desteklenir()
    {
        var withCategory = new List<Product>
        {
            new() { Name = "A", Category = new Category { Name = "Yapı" } },
            new() { Name = "B", Category = new Category { Name = "Hizmet" } },
        }.AsQueryable();

        var result = withCategory.ToDynamic(new DynamicQuery { Filter = new Filter { Field = "Category.Name", Value = "Hizmet" } });

        Names(result).Should().Equal("B");
    }

    [Theory]
    [InlineData("Olmayan")]
    [InlineData("Name.Olmayan")]
    [InlineData("Name); DROP TABLE Products;--")]
    public void Bilinmeyen_alan_reddedilir(string field)
    {
        var act = () => Apply(new Filter { Field = field, Value = "x" });

        act.Should().Throw<ArgumentException>().WithMessage("*Bilinmeyen alan*");
    }

    [Fact]
    public void Gecersiz_deger_anlamli_hata_verir()
    {
        var act = () => Apply(new Filter { Field = "Quantity", Value = "on" });

        act.Should().Throw<ArgumentException>().WithMessage("*Quantity*geçersiz değer*");
    }

    [Fact]
    public void Metin_operatoru_metin_olmayan_alanda_reddedilir()
    {
        var act = () => Apply(new Filter { Field = "Quantity", Operator = FilterOperator.Contains, Value = "1" });

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Bos_filtre_reddedilir()
    {
        var act = () => Apply(new Filter());

        act.Should().Throw<ArgumentException>();
    }
}
