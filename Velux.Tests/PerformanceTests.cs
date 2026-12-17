using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Velux.Api.Data;
using Velux.Api.Services;
using Velux.Shared.Model;
using Xunit.Abstractions;

namespace Velux.Tests;

// NFR3: En sammenligning af alle alternativer i en kategori beregnes på under 2 sekunder.
// Testen beregner de fem alternativer fra datagrundlaget fem gange og måler tiden med et Stopwatch.
// Tiderne skrives i testens output, så de kan bruges i rapporten.
public class PerformanceTests(ITestOutputHelper output) : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");

    public void Dispose() => connection.Dispose();

    private AppDbContext NewDb() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);

    private static MaterialAlternative Material(string name, Supplier supplier, MaterialCategory category, decimal ef, decimal premium, string sourceType)
    {
        var alternative = new MaterialAlternative { Name = name, SupplierId = supplier.Id, MaterialCategoryId = category.Id };
        alternative.CO2eData.Add(new CO2eData { Value = ef, SourceType = sourceType, Status = CO2eData.Approved, Version = 1 });
        alternative.Prices.Add(new Price { Amount = premium, Currency = "USD", ValidFrom = new DateOnly(2026, 11, 24) });
        return alternative;
    }

    [Fact]
    public async Task NFR3_Comparison_of_all_alternatives_under_2_seconds()
    {
        connection.Open();

        // De fem alternativer fra datagrundlaget.
        var industry = new Supplier { Name = "European Aluminium", Country = "EU/EFTA/UK" };
        var velux = new Supplier { Name = "VELUX", Country = "Denmark" };
        var hydro = new Supplier { Name = "Norsk Hydro ASA", Country = "Norway" };
        var alcoa = new Supplier { Name = "Alcoa", Country = "Norway" };
        var category = new MaterialCategory { Name = "Aluminium", KgPerFunctionalUnit = 4.14m };
        var alternatives = new[]
        {
            Material("EU consumption mix", industry, category, 10.1m, 0, CO2eData.IndustryAverage),
            Material("VELUX current aluminium mix", velux, category, 6.6m, 0, CO2eData.IndustryAverage),
            Material("Hydro REDUXA 4.0", hydro, category, 4.07m, 30, CO2eData.Verified),
            Material("Hydro CIRCAL 75R", hydro, category, 1.86m, 150, CO2eData.Verified),
            Material("Alcoa EcoLum", alcoa, category, 5.0m, 30, CO2eData.OwnNumber)
        };

        await using (var db = NewDb())
        {
            await db.Database.EnsureCreatedAsync();
            db.AddRange(industry, velux, hydro, alcoa, category);
            db.AddRange(alternatives);
            db.Add(new ExchangeRate { Currency = "USD", RateToDKK = 6.78m });
            await db.SaveChangesAsync();
        }

        // Fem målinger. Hver måling henter data fra databasen og beregner hele sammenligningen.
        var times = new List<double>();
        for (var run = 1; run <= 5; run++)
        {
            await using var db = NewDb();
            var service = new ComparisonService(db, new SupplierService(db),
                new AdministrationService(db, new PasswordHasher<User>()), new ComparisonCalculator());

            var comparison = new Comparison { Name = "NFR3", QuantityTonnes = 5000 };
            foreach (var a in alternatives) comparison.AddResult(new ComparisonResult { MaterialAlternativeId = a.Id });

            var stopwatch = Stopwatch.StartNew();
            var (_, errors) = await service.CalculateAsync(comparison);
            stopwatch.Stop();

            Assert.Empty(errors);
            times.Add(stopwatch.Elapsed.TotalSeconds);
            output.WriteLine($"Run {run}: {stopwatch.Elapsed.TotalMilliseconds:F1} ms");
        }

        output.WriteLine($"Slowest: {times.Max() * 1000:F1} ms, average: {times.Average() * 1000:F1} ms");
        Assert.All(times, t => Assert.True(t < 2.0, $"A run took {t:F2} s"));
    }
}
