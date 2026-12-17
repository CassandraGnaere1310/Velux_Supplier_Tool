using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Velux.Api.Controllers;
using Velux.Api.Data;
using Velux.Api.Services;
using Velux.Shared.Model;

namespace Velux.Tests;

// Tests af dataregler mod en rigtig database i hukommelsen.
// De tjekker, hvad der faktisk bliver gemt.
public class DataRuleTests : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");

    public DataRuleTests()
    {
        connection.Open();
        using var db = NewDb();
        db.Database.EnsureCreated();
    }

    public void Dispose() => connection.Dispose();

    private AppDbContext NewDb() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);

    // Laver en ComparisonService med de rigtige services.
    private static ComparisonService Comparisons(AppDbContext db) =>
        new(db, new SupplierService(db), new AdministrationService(db, new PasswordHasher<User>()), new ComparisonCalculator());

    // Laver et materiale med én godkendt CO₂e-værdi og én pris.
    private static MaterialAlternative Material(string name, Supplier supplier, MaterialCategory category, decimal ef, decimal premium,
        string sourceType = CO2eData.Verified)
    {
        var alternative = new MaterialAlternative { Name = name, SupplierId = supplier.Id, MaterialCategoryId = category.Id };
        alternative.CO2eData.Add(new CO2eData
        {
            Value = ef, SourceType = sourceType, Status = CO2eData.Approved, Version = 1,
            SubmittedDate = new DateTimeOffset(2026, 11, 24, 0, 0, 0, TimeSpan.Zero)
        });
        alternative.Prices.Add(new Price { Amount = premium, Currency = "USD", ValidFrom = new DateOnly(2026, 11, 24) });
        return alternative;
    }

    [Fact]
    public async Task UT14_No_document_no_verified()
    {
        Guid dataId;
        await using (var db = NewDb())
        {
            var supplier = new Supplier { Name = "Alcoa", Country = "Norway" };
            var category = new MaterialCategory { Name = "Aluminium", KgPerFunctionalUnit = 4.14m };
            var ecolum = new MaterialAlternative { Name = "Alcoa EcoLum", SupplierId = supplier.Id, MaterialCategoryId = category.Id };
            var data = new CO2eData { Value = 5.0m, SourceType = CO2eData.OwnNumber, Status = CO2eData.Submitted };
            ecolum.CO2eData.Add(data);
            db.AddRange(supplier, category, ecolum);
            await db.SaveChangesAsync();
            dataId = data.Id;
        }

        await using (var db = NewDb())
        {
            var errors = await new ReviewService(db).ReviewAsync(dataId,
                new ReviewDecision { Approve = true, SourceType = CO2eData.Verified }, Guid.CreateVersion7());
            Assert.Contains(errors, e => e.Contains("cannot be marked Verified"));
        }

        await using (var db = NewDb())
        {
            var data = await db.CO2eData.SingleAsync(d => d.Id == dataId);
            Assert.Equal(CO2eData.OwnNumber, data.SourceType);
            Assert.Equal(CO2eData.Submitted, data.Status);
        }
    }

    [Fact]
    public async Task UT15_Changes_create_versions()
    {
        Guid alternativeId;
        await using (var db = NewDb())
        {
            var supplier = new Supplier { Name = "Norsk Hydro ASA", Country = "Norway" };
            var category = new MaterialCategory { Name = "Aluminium", KgPerFunctionalUnit = 4.14m };
            db.AddRange(supplier, category);
            await db.SaveChangesAsync();

            var reduxa = new MaterialAlternative { Name = "Hydro REDUXA 4.0", SupplierId = supplier.Id, MaterialCategoryId = category.Id };
            reduxa.CO2eData.Add(new CO2eData { Value = 4.07m });
            reduxa.Prices.Add(new Price { Amount = 30, Currency = "USD" });
            var (saved, errors) = await new SupplierService(db).SaveAlternativeAsync(reduxa);
            Assert.Empty(errors);
            alternativeId = saved!.Id;
        }

        await using (var db = NewDb())
        {
            var service = new SupplierService(db);
            var reduxa = (await service.GetAlternativeAsync(alternativeId))!;
            reduxa.CO2eData.Add(new CO2eData { Value = 4.0m, MaterialAlternativeId = alternativeId });
            reduxa.Prices.Add(new Price { Amount = 35, Currency = "USD", MaterialAlternativeId = alternativeId });
            var (_, errors) = await service.SaveAlternativeAsync(reduxa);
            Assert.Empty(errors);
        }

        await using (var db = NewDb())
        {
            var co2e = await db.CO2eData.Where(d => d.MaterialAlternativeId == alternativeId).OrderBy(d => d.Version).ToListAsync();
            var prices = await db.Prices.Where(p => p.MaterialAlternativeId == alternativeId).OrderBy(p => p.Version).ToListAsync();
            Assert.Equal(new[] { 4.07m, 4.0m }, co2e.Select(d => d.Value));
            Assert.Equal(new[] { 1, 2 }, co2e.Select(d => d.Version));
            Assert.All(co2e, d => Assert.Equal(CO2eData.OwnNumber, d.SourceType));
            Assert.Equal(new[] { 30m, 35m }, prices.Select(p => p.Amount));
            Assert.Equal(new[] { 1, 2 }, prices.Select(p => p.Version));
        }
    }

    [Fact]
    public async Task UT16_Saved_comparison_is_frozen()
    {
        var supplier = new Supplier { Name = "Norsk Hydro ASA", Country = "Norway" };
        var industry = new Supplier { Name = "European Aluminium", Country = "EU/EFTA/UK" };
        var category = new MaterialCategory { Name = "Aluminium", KgPerFunctionalUnit = 4.14m };
        var user = new User { Name = "Procurement Employee", Email = "procurement@velux.example", Role = UserRoles.Procurement };
        var baseline = Material("EU consumption mix", industry, category, 10.1m, 0, CO2eData.IndustryAverage);
        var reduxa = Material("Hydro REDUXA 4.0", supplier, category, 4.07m, 30);
        var usd = new ExchangeRate { Currency = "USD", RateToDKK = 6.78m };

        await using (var db = NewDb())
        {
            db.AddRange(supplier, industry, category, user, baseline, reduxa, usd);
            await db.SaveChangesAsync();
        }

        Guid comparisonId;
        await using (var db = NewDb())
        {
            var comparison = new Comparison { Name = "Base case", QuantityTonnes = 5000 };
            comparison.AddResult(new ComparisonResult { MaterialAlternativeId = baseline.Id });
            comparison.AddResult(new ComparisonResult { MaterialAlternativeId = reduxa.Id });
            var (saved, errors) = await Comparisons(db).SaveAsync(comparison, user.Id);
            Assert.Empty(errors);
            comparisonId = saved!.Id;
        }

        await using (var db = NewDb())
        {
            (await db.ExchangeRates.SingleAsync(r => r.Currency == "USD")).RateToDKK = 7.00m;
            db.CO2eData.Add(new CO2eData
            {
                Value = 3.0m, SourceType = CO2eData.Verified, Status = CO2eData.Approved, Version = 2,
                SubmittedDate = new DateTimeOffset(2026, 12, 5, 0, 0, 0, TimeSpan.Zero), MaterialAlternativeId = reduxa.Id
            });
            await db.SaveChangesAsync();
        }

        await using (var db = NewDb())
        {
            var reopened = (await Comparisons(db).GetAsync(comparisonId))!;
            var result = reopened.Results.Single(r => r.MaterialAlternativeId == reduxa.Id);
            Assert.Equal(20_350m, result.TotalCO2e);
            Assert.Equal(30_150m, result.CO2eSaved);
            Assert.Equal(1_017_000m, result.ExtraCostDKK);
            Assert.Equal(33.73m, Math.Round(result.AbatementCost!.Value, 2));
            Assert.Equal(4.07m, result.EmissionFactor);
        }
    }

    // Adgang

    // Laver en SuppliersController, hvor den indloggede bruger er den givne bruger.
    private static SuppliersController SuppliersAs(AppDbContext db, User user) =>
        new(new SupplierService(db))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = AccountService.CreatePrincipal(user) }
            }
        };

    [Fact]
    public async Task UT17_Access_by_role()
    {
        var hydro = new Supplier { Name = "Norsk Hydro ASA", Country = "Norway" };
        var alcoa = new Supplier { Name = "Alcoa", Country = "Norway" };
        var category = new MaterialCategory { Name = "Aluminium", KgPerFunctionalUnit = 4.14m };
        var reduxa = Material("Hydro REDUXA 4.0", hydro, category, 4.07m, 30);
        var ecolum = Material("Alcoa EcoLum", alcoa, category, 5.0m, 30, CO2eData.OwnNumber);
        var hydroUser = new User { Name = "Hydro", Email = "hydro@supplier.example", Role = UserRoles.SupplierRepresentative, SupplierId = hydro.Id };
        var procurement = new User { Name = "Procurement Employee", Email = "procurement@velux.example", Role = UserRoles.Procurement };

        await using (var db = NewDb())
        {
            db.AddRange(hydro, alcoa, category, reduxa, ecolum);
            await db.SaveChangesAsync();
        }

        await using (var db = NewDb())
        {
            var asHydro = SuppliersAs(db, hydroUser);

            // Leverandøren kan se sine egne materialer.
            var own = await asHydro.GetSupplierAlternatives(hydro.Id);
            Assert.Null(own.Result);
            Assert.Equal("Hydro REDUXA 4.0", Assert.Single(own.Value!).Name);

            // Men får 403 Forbidden for en anden leverandørs materialer.
            var other = await asHydro.GetSupplierAlternatives(alcoa.Id);
            Assert.IsType<ForbidResult>(other.Result);

            // Og kan ikke gemme data på en anden leverandør.
            var attempt = new MaterialAlternative { Name = "Fake EcoLum", SupplierId = alcoa.Id, MaterialCategoryId = category.Id };
            attempt.CO2eData.Add(new CO2eData { Value = 1.0m });
            Assert.IsType<ForbidResult>(await asHydro.SaveAlternative(attempt));

            // En leverandør får kun sin egen leverandør i listen.
            Assert.Equal(hydro.Id, Assert.Single(await asHydro.GetSuppliers()).Id);
        }

        await using (var db = NewDb())
        {
            // Intet blev gemt hos Alcoa.
            Assert.Equal(1, await db.Alternatives.CountAsync(a => a.SupplierId == alcoa.Id));

            // En VELUX-medarbejder må se alle leverandører.
            var asProcurement = SuppliersAs(db, procurement);
            var alcoaData = await asProcurement.GetSupplierAlternatives(alcoa.Id);
            Assert.Null(alcoaData.Result);
            Assert.Single(alcoaData.Value!);
        }

        // Uden login: hele controlleren kræver login ([Authorize]).
        Assert.NotEmpty(typeof(SuppliersController).GetCustomAttributes(typeof(AuthorizeAttribute), true));
    }

    // Visning

    [Fact]
    public async Task UT19_Sorting_and_baseline()
    {
        var hydro = new Supplier { Name = "Norsk Hydro ASA", Country = "Norway" };
        var alcoa = new Supplier { Name = "Alcoa", Country = "Norway" };
        var industry = new Supplier { Name = "European Aluminium", Country = "EU/EFTA/UK" };
        var category = new MaterialCategory { Name = "Aluminium", KgPerFunctionalUnit = 4.14m };
        var user = new User { Name = "Procurement Employee", Email = "procurement@velux.example", Role = UserRoles.Procurement };
        var baseline = Material("EU consumption mix", industry, category, 10.1m, 0, CO2eData.IndustryAverage);
        var ecolum = Material("Alcoa EcoLum", alcoa, category, 5.0m, 30, CO2eData.OwnNumber);
        var reduxa = Material("Hydro REDUXA 4.0", hydro, category, 4.07m, 30);
        var circal = Material("Hydro CIRCAL 75R", hydro, category, 1.86m, 150);
        var usd = new ExchangeRate { Currency = "USD", RateToDKK = 6.78m };

        await using (var db = NewDb())
        {
            db.AddRange(hydro, alcoa, industry, category, user, baseline, ecolum, reduxa, circal, usd);
            await db.SaveChangesAsync();
        }

        // Alternativerne tilføjes i en tilfældig rækkefølge. Det første er baseline.
        Guid comparisonId;
        await using (var db = NewDb())
        {
            var comparison = new Comparison { Name = "Sorting", QuantityTonnes = 5000 };
            foreach (var a in new[] { baseline, ecolum, reduxa, circal })
                comparison.AddResult(new ComparisonResult { MaterialAlternativeId = a.Id });
            var (saved, errors) = await Comparisons(db).SaveAsync(comparison, user.Id);
            Assert.Empty(errors);
            comparisonId = saved!.Id;
        }

        await using (var db = NewDb())
        {
            var reopened = (await Comparisons(db).GetAsync(comparisonId))!;

            // Baseline først, derefter laveste CO₂e: CIRCAL (1.86), REDUXA (4.07), EcoLum (5.0).
            Assert.Equal(new[] { baseline.Id, circal.Id, reduxa.Id, ecolum.Id },
                reopened.Results.Select(r => r.MaterialAlternativeId));
            Assert.True(reopened.Results[0].IsBaseline);
            Assert.Single(reopened.Results, r => r.IsBaseline);
        }
    }
}
