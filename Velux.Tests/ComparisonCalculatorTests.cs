using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Velux.Api.Data;
using Velux.Api.Services;
using Velux.Shared.Model;

namespace Velux.Tests;

// Unit tests af beregningen.
// De første fire tests bruger tallene fra regnearket som forventet resultat: 5.000 t mod EU-forbrugsmixet.
public class ComparisonCalculatorTests
{
    private static readonly Guid Aluminium = Guid.CreateVersion7();

    // Fælles testdata: ét teknisk krav, valutakurser og kg aluminium pr. m² vindue.
    private static readonly TechnicalRequirement Tensile =
        new() { Property = "Tensile strength", RequiredValue = 160, Unit = "MPa", MaterialCategoryId = Aluminium };

    private static readonly Dictionary<string, decimal> Rates = new() { ["DKK"] = 1, ["USD"] = 6.78m, ["EUR"] = 7.46m };

    private const decimal KgPerFunctionalUnit = 4.14m;

    // Laver et materiale med godkendt CO₂e-værdi, en pris i USD pr. tons og en trækstyrke.
    private static MaterialAlternative Alt(string name, decimal ef, decimal? premiumUsdPerTonne, decimal? tensile = 175)
    {
        var alt = new MaterialAlternative { Name = name, MaterialCategoryId = Aluminium };
        alt.CO2eData.Add(new CO2eData { Value = ef, Status = CO2eData.Approved, SourceType = CO2eData.Verified });
        if (premiumUsdPerTonne is decimal p) alt.Prices.Add(new Price { Amount = p, Currency = "USD", ValidFrom = new DateOnly(2026, 1, 1) });
        if (tensile is decimal t) alt.TechnicalSpecifications.Add(new TechnicalSpecification { Property = "Tensile strength", Value = t, Unit = "MPa" });
        return alt;
    }

    // Laver en sammenligning med alternativerne (det første er baseline) og beregner den.
    private static (Comparison Comparison, List<string> Errors) Run(decimal tonnes, params MaterialAlternative[] alts) =>
        RunWith([Tensile], tonnes, alts);

    private static (Comparison Comparison, List<string> Errors) RunWith(List<TechnicalRequirement> requirements,
        decimal tonnes, params MaterialAlternative[] alts)
    {
        var comparison = new Comparison { Name = "Test", QuantityTonnes = tonnes };
        foreach (var a in alts) comparison.AddResult(new ComparisonResult { MaterialAlternativeId = a.Id });
        return (comparison, Calculate(comparison, requirements, alts));
    }

    private static List<string> Calculate(Comparison comparison, List<TechnicalRequirement> requirements, params MaterialAlternative[] alts) =>
        new ComparisonCalculator().Calculate(comparison, alts.ToDictionary(a => a.Id), requirements, Rates, KgPerFunctionalUnit);

    // Finder resultatet for ét materiale.
    private static ComparisonResult Result(Comparison c, MaterialAlternative a) => c.Results.Single(r => r.MaterialAlternativeId == a.Id);

    // Beregning – sammenlignet med regnearket

    [Fact]
    public void UT1_Co2e_per_functional_unit()
    {
        var baseline = Alt("EU consumption mix", 10.1m, 0);
        var reduxa = Alt("Hydro REDUXA 4.0", 4.07m, 30);
        var circal = Alt("Hydro CIRCAL 75R", 1.86m, 150);
        var ecolum = Alt("Alcoa EcoLum", 5.0m, 30);

        var (c, errors) = Run(5000, baseline, reduxa, circal, ecolum);

        Assert.Empty(errors);
        Assert.Equal(41.81m, Math.Round(Result(c, baseline).CO2ePerFunctionalUnit!.Value, 2));
        Assert.Equal(16.85m, Math.Round(Result(c, reduxa).CO2ePerFunctionalUnit!.Value, 2));
        Assert.Equal(7.70m, Math.Round(Result(c, circal).CO2ePerFunctionalUnit!.Value, 2));
        Assert.Equal(20.70m, Math.Round(Result(c, ecolum).CO2ePerFunctionalUnit!.Value, 2));
    }

    [Fact]
    public void UT2_Co2e_saved()
    {
        var baseline = Alt("EU consumption mix", 10.1m, 0);
        var reduxa = Alt("Hydro REDUXA 4.0", 4.07m, 30);
        var circal = Alt("Hydro CIRCAL 75R", 1.86m, 150);
        var ecolum = Alt("Alcoa EcoLum", 5.0m, 30);

        var (c, errors) = Run(5000, baseline, reduxa, circal, ecolum);

        Assert.Empty(errors);
        Assert.Equal(30150.00m, Math.Round(Result(c, reduxa).CO2eSaved!.Value, 2));
        Assert.Equal(59.70m, Math.Round(Result(c, reduxa).CO2eSavedPercent!.Value, 2));
        Assert.Equal(41200.00m, Math.Round(Result(c, circal).CO2eSaved!.Value, 2));
        Assert.Equal(81.58m, Math.Round(Result(c, circal).CO2eSavedPercent!.Value, 2));
        Assert.Equal(25500.00m, Math.Round(Result(c, ecolum).CO2eSaved!.Value, 2));
        Assert.Equal(50.50m, Math.Round(Result(c, ecolum).CO2eSavedPercent!.Value, 2));
    }

    [Fact]
    public void UT3_Extra_cost_in_DKK()
    {
        var baseline = Alt("EU consumption mix", 10.1m, 0);
        var reduxa = Alt("Hydro REDUXA 4.0", 4.07m, 30);
        var circal = Alt("Hydro CIRCAL 75R", 1.86m, 150);
        var ecolum = Alt("Alcoa EcoLum", 5.0m, 30);

        var (c, errors) = Run(5000, baseline, reduxa, circal, ecolum);

        Assert.Empty(errors);
        Assert.Equal(1_017_000.00m, Math.Round(Result(c, reduxa).ExtraCostDKK!.Value, 2));
        Assert.Equal(5_085_000.00m, Math.Round(Result(c, circal).ExtraCostDKK!.Value, 2));
        Assert.Equal(1_017_000.00m, Math.Round(Result(c, ecolum).ExtraCostDKK!.Value, 2));
    }

    [Fact]
    public void UT4_Cost_per_tonne_co2e_saved()
    {
        var baseline = Alt("EU consumption mix", 10.1m, 0);
        var reduxa = Alt("Hydro REDUXA 4.0", 4.07m, 30);
        var circal = Alt("Hydro CIRCAL 75R", 1.86m, 150);
        var ecolum = Alt("Alcoa EcoLum", 5.0m, 30);

        var (c, errors) = Run(5000, baseline, reduxa, circal, ecolum);

        Assert.Empty(errors);
        Assert.Equal(33.73m, Math.Round(Result(c, reduxa).AbatementCost!.Value, 2));
        Assert.Equal(123.42m, Math.Round(Result(c, circal).AbatementCost!.Value, 2));
        Assert.Equal(39.88m, Math.Round(Result(c, ecolum).AbatementCost!.Value, 2));
    }

    [Fact]
    public void UT5_No_price()
    {
        var baseline = Alt("EU consumption mix", 10.1m, 0);
        var noPrice = Alt("Material without price", 4.07m, null);

        var (c, errors) = Run(5000, baseline, noPrice);
        var result = Result(c, noPrice);

        Assert.Empty(errors);
        Assert.Null(result.ExtraCostDKK);
        Assert.Null(result.AbatementCost);
    }

    [Fact]
    public void UT6_No_co2e_saving()
    {
        var baseline = Alt("EU consumption mix", 10.1m, 0);
        var same = Alt("Same CO2e", 10.1m, 30);
        var higher = Alt("Higher CO2e", 12.0m, 30);

        var (c, errors) = Run(5000, baseline, same, higher);

        Assert.Empty(errors);
        Assert.Null(Result(c, same).AbatementCost);
        Assert.Null(Result(c, higher).AbatementCost);
        Assert.True(Result(c, same).CO2eSaved <= 0);
        Assert.True(Result(c, higher).CO2eSaved <= 0);
    }

    [Fact]
    public void UT7_Change_of_baseline()
    {
        var euMix = Alt("EU consumption mix", 10.1m, 0);
        var veluxMix = Alt("VELUX current aluminium mix", 6.6m, 0);
        var reduxa = Alt("Hydro REDUXA 4.0", 4.07m, 30);

        var (c, _) = Run(5000, euMix, veluxMix, reduxa);
        Assert.Equal(30_150m, Result(c, reduxa).CO2eSaved);

        c.SelectBaseline(Result(c, veluxMix).Id);
        var errors = Calculate(c, [Tensile], euMix, veluxMix, reduxa);

        Assert.Empty(errors);
        Assert.Single(c.Results, r => r.IsBaseline);
        Assert.Equal(0m, Result(c, veluxMix).CO2eSaved);
        Assert.Equal(0m, Result(c, veluxMix).ExtraCostDKK);
        Assert.Equal(12_650m, Result(c, reduxa).CO2eSaved);
        Assert.Equal(-17_500m, Result(c, euMix).CO2eSaved);
        Assert.Equal(80.40m, Math.Round(Result(c, reduxa).AbatementCost!.Value, 2));
    }

    // Hvilke data der sammenlignes

    [Fact]
    public void UT8_Only_approved_data()
    {
        var alt = new MaterialAlternative { Name = "Hydro REDUXA 4.0", MaterialCategoryId = Aluminium };
        alt.CO2eData.AddRange(new[]
        {
            new CO2eData { Value = 4.20m, Version = 1, Status = CO2eData.Approved },
            new CO2eData { Value = 4.07m, Version = 2, Status = CO2eData.Approved },
            new CO2eData { Value = 1.00m, Version = 3, Status = CO2eData.Submitted },
            new CO2eData { Value = 0.50m, Version = 4, Status = CO2eData.Rejected }
        });

        var (c, errors) = Run(1, Alt("EU consumption mix", 10.1m, 0), alt);

        Assert.Empty(errors);
        Assert.Equal(4.07m, Result(c, alt).TotalCO2e);
    }

    [Fact]
    public void UT9_No_approved_data()
    {
        var alt = new MaterialAlternative { Name = "New material", MaterialCategoryId = Aluminium };
        alt.CO2eData.Add(new CO2eData { Value = 2m, Status = CO2eData.Submitted });

        var (_, errors) = Run(1, Alt("EU consumption mix", 10.1m, 0), alt);

        Assert.Contains(errors, e => e.Contains("New material") && e.Contains("no approved"));
    }

    [Fact]
    public void UT10_Valid_price()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var reduxa = Alt("Hydro REDUXA 4.0", 4.07m, null);
        reduxa.Prices.AddRange(new[]
        {
            new Price { Amount = 20, Currency = "USD", Version = 1, ValidFrom = today.AddDays(-365) },
            new Price { Amount = 30, Currency = "USD", Version = 2, ValidFrom = today.AddDays(-10) },
            new Price { Amount = 99, Currency = "USD", Version = 3, ValidFrom = today.AddDays(30) }
        });

        var (c, errors) = Run(5000, Alt("EU consumption mix", 10.1m, 0), reduxa);

        Assert.Empty(errors);
        Assert.Equal(1_017_000m, Result(c, reduxa).ExtraCostDKK);
    }

    // Teknisk tjek

    [Fact]
    public void UT11_Met_not_met_unknown()
    {
        var requirement = new TechnicalRequirement
        {
            Property = "Tensile strength", RequiredValue = 215, Unit = "MPa", MaterialCategoryId = Aluminium
        };
        var above = Alt("Above", 4m, 0, tensile: 220);
        var exactly = Alt("Exactly", 4m, 0, tensile: 215);
        var below = Alt("Below", 4m, 0, tensile: 200);
        var missing = Alt("Missing", 4m, 0, tensile: null);

        var (c, _) = RunWith([requirement], 1, above, exactly, below, missing);

        Assert.Equal(AssessmentStatus.Met, Result(c, above).TechnicalAssessments.Single().Status);
        Assert.Equal(AssessmentStatus.Met, Result(c, exactly).TechnicalAssessments.Single().Status);
        Assert.Equal(AssessmentStatus.NotMet, Result(c, below).TechnicalAssessments.Single().Status);
        Assert.Equal(AssessmentStatus.Unknown, Result(c, missing).TechnicalAssessments.Single().Status);

        // Den gemte samlede status følger de samme tre værdier.
        Assert.Equal(AssessmentStatus.Met, Result(c, exactly).TechnicalStatus);
        Assert.Equal(AssessmentStatus.NotMet, Result(c, below).TechnicalStatus);
        Assert.Equal(AssessmentStatus.Unknown, Result(c, missing).TechnicalStatus);
    }

    // Dataregler

    [Fact]
    public void UT12_Unit_conversion()
    {
        var perTonne = new CO2eData { Value = 4070, InputUnit = CO2eData.PerTonne };
        perTonne.NormaliseUnit();
        Assert.Equal(4.07m, perTonne.Value);
        Assert.Equal(CO2eData.PerKg, perTonne.InputUnit);

        var perKg = new CO2eData { Value = 4.07m, InputUnit = CO2eData.PerKg };
        perKg.NormaliseUnit();
        Assert.Equal(4.07m, perKg.Value);
        Assert.Equal(CO2eData.PerKg, perKg.InputUnit);
    }

    [Fact]
    public void UT13_Invalid_input_in_the_calculation()
    {
        var baseline = Alt("EU consumption mix", 10.1m, 0);
        var reduxa = Alt("Hydro REDUXA 4.0", 4.07m, 30);

        var (onlyOne, errorsOne) = Run(5000, baseline);
        var (zero, errorsZero) = Run(0, baseline, reduxa);
        var (negative, errorsNegative) = Run(-5, baseline, reduxa);

        Assert.Contains(errorsOne, e => e.Contains("at least two"));
        Assert.Contains(errorsZero, e => e.Contains("greater than 0"));
        Assert.Contains(errorsNegative, e => e.Contains("greater than 0"));
        Assert.All(onlyOne.Results.Concat(zero.Results).Concat(negative.Results), r => Assert.Null(r.TotalCO2e));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task UT13_Invalid_co2e_is_not_saved(decimal value)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();

        var supplier = new Supplier { Name = "Alcoa", Country = "Norway" };
        var category = new MaterialCategory { Name = "Aluminium", KgPerFunctionalUnit = 4.14m };
        db.AddRange(supplier, category);
        await db.SaveChangesAsync();

        var material = new MaterialAlternative { Name = "Alcoa EcoLum", SupplierId = supplier.Id, MaterialCategoryId = category.Id };
        material.CO2eData.Add(new CO2eData { Value = value });

        var (saved, errors) = await new SupplierService(db).SaveAlternativeAsync(material);

        Assert.Null(saved);
        Assert.Contains(errors, e => e.Contains("greater than 0"));
        Assert.Equal(0, await db.Alternatives.CountAsync());
        Assert.Equal(0, await db.CO2eData.CountAsync());
    }

    // Valuta

    [Fact]
    public void UT18_Currency_conversion()
    {
        // Baseline i USD, alternativerne i EUR og DKK. Hver pris omregnes med sin egen kurs.
        var baseline = Alt("EU consumption mix", 10.1m, null);
        baseline.Prices.Add(new Price { Amount = 50, Currency = "USD", ValidFrom = new DateOnly(2026, 1, 1) });
        var inEur = Alt("Price in EUR", 4.07m, null);
        inEur.Prices.Add(new Price { Amount = 100, Currency = "EUR", ValidFrom = new DateOnly(2026, 1, 1) });
        var inDkk = Alt("Price in DKK", 5.0m, null);
        inDkk.Prices.Add(new Price { Amount = 400, Currency = "DKK", ValidFrom = new DateOnly(2026, 1, 1) });

        var (c, errors) = Run(10, baseline, inEur, inDkk);

        // 10 t × (100 EUR × 7.46 − 50 USD × 6.78) = 10 × (746 − 339) = DKK 4,070
        // 10 t × (400 DKK × 1 − 50 USD × 6.78) = 10 × (400 − 339) = DKK 610
        Assert.Empty(errors);
        Assert.Equal(4_070.00m, Math.Round(Result(c, inEur).ExtraCostDKK!.Value, 2));
        Assert.Equal(610.00m, Math.Round(Result(c, inDkk).ExtraCostDKK!.Value, 2));
    }

    [Fact]
    public void UT18_Missing_exchange_rate_gives_an_error()
    {
        var baseline = Alt("EU consumption mix", 10.1m, 0);
        var inNok = Alt("Price in NOK", 4.07m, null);
        inNok.Prices.Add(new Price { Amount = 300, Currency = "NOK", ValidFrom = new DateOnly(2026, 1, 1) });

        var (c, errors) = Run(10, baseline, inNok);

        Assert.Contains(errors, e => e.Contains("Price in NOK") && e.Contains("no exchange rate for NOK"));
        Assert.All(c.Results, r => Assert.Null(r.ExtraCostDKK));
    }

    // Andre dataregler

    [Theory]
    [InlineData(CO2eData.Verified, true, true)]
    [InlineData(CO2eData.Verified, false, false)]
    [InlineData(CO2eData.OwnNumber, false, true)]
    [InlineData(CO2eData.IndustryAverage, false, true)]
    public void Verified_requires_a_document(string sourceType, bool hasDocument, bool allowed) =>
        Assert.Equal(allowed, CO2eData.CanBeVerified(sourceType, hasDocument));
}
