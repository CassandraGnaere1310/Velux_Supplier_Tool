using Microsoft.EntityFrameworkCore;
using Velux.Api.Data;
using Velux.Shared.Model;

namespace Velux.Api.Services;

// Henter data til en sammenligning, lader ComparisonCalculator regne, og gemmer resultatet.
public class ComparisonService(AppDbContext db, SupplierService suppliers, AdministrationService administration, ComparisonCalculator calculator)
{
    // Beregner en sammenligning med de nyeste godkendte data, priser og valutakurser.
    public async Task<(Comparison Comparison, List<string> Errors)> CalculateAsync(Comparison comparison)
    {
        var alternatives = await GetAlternativesAsync(comparison);

        // Kategorien giver de tekniske krav og kg pr. funktionel enhed.
        var categoryId = alternatives.Values.Select(a => a.MaterialCategoryId).FirstOrDefault();
        var category = await db.Categories.AsNoTracking().Include(c => c.Requirements).FirstOrDefaultAsync(c => c.Id == categoryId);
        if (category is null) return (comparison, ["Choose a material category."]);

        var rates = await administration.GetDkkPerCurrencyAsync();
        var errors = calculator.Calculate(comparison, alternatives, category.Requirements, rates, category.KgPerFunctionalUnit);

        // Materialet sendes med, så klienten kan vise navn og leverandør.
        if (errors.Count == 0)
            foreach (var result in comparison.Results)
                result.MaterialAlternative = alternatives[result.MaterialAlternativeId];

        return (comparison, errors);
    }

    // Beregner og gemmer en sammenligning sammen med dens resultater.
    public async Task<(Comparison? Saved, List<string> Errors)> SaveAsync(Comparison comparison, Guid userId)
    {
        if (string.IsNullOrWhiteSpace(comparison.Name)) return (null, ["Give the comparison a name."]);

        var (calculated, errors) = await CalculateAsync(comparison);
        if (errors.Count > 0) return (null, errors);

        // Er sammenligningen gemt før, erstattes den.
        var old = await db.Comparisons.FirstOrDefaultAsync(c => c.Id == comparison.Id);
        if (old is not null) db.Comparisons.Remove(old);
        await db.SaveChangesAsync();

        calculated.UserId = userId;
        calculated.CreatedDate = DateTimeOffset.Now;
        foreach (var result in calculated.Results)
        {
            result.ComparisonId = calculated.Id;
            result.MaterialAlternative = null; // ellers forsøger EF at gemme materialet igen
        }
        db.Comparisons.Add(calculated);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        return (await GetAsync(calculated.Id), []);
    }

    // Åbner en gemt sammenligning. Intet regnes om, så tallene er de samme som da den blev gemt.
    public async Task<Comparison?> GetAsync(Guid id)
    {
        var comparison = await db.Comparisons.AsNoTracking().Include(c => c.Results).FirstOrDefaultAsync(c => c.Id == id);
        if (comparison is null) return null;

        var alternatives = await GetAlternativesAsync(comparison);
        var categoryId = alternatives.Values.Select(a => a.MaterialCategoryId).FirstOrDefault();
        var kgPerFunctionalUnit = await db.Categories.Where(c => c.Id == categoryId)
            .Select(c => (decimal?)c.KgPerFunctionalUnit).FirstOrDefaultAsync();

        foreach (var result in comparison.Results)
        {
            // Visningsværdier, der kan udledes af de gemte tal.
            result.MaterialAlternative = alternatives.GetValueOrDefault(result.MaterialAlternativeId);
            result.EmissionFactor = comparison.QuantityTonnes > 0 ? result.TotalCO2e / comparison.QuantityTonnes : null;
            result.CO2ePerFunctionalUnit = result.EmissionFactor * kgPerFunctionalUnit;
            result.SourceType = result.MaterialAlternative?.DataSource();
        }

        // Baseline først, derefter laveste CO₂e.
        comparison.Results = comparison.Results.OrderByDescending(r => r.IsBaseline).ThenBy(r => r.TotalCO2e).ToList();
        return comparison;
    }

    // Alle gemte sammenligninger, nyeste først.
    public async Task<List<Comparison>> GetAllAsync() =>
        (await db.Comparisons.AsNoTracking().ToListAsync()).OrderByDescending(c => c.CreatedDate).ToList();

    // Henter materialerne i sammenligningen med deres data, priser og tekniske værdier.
    private async Task<Dictionary<Guid, MaterialAlternative>> GetAlternativesAsync(Comparison comparison) =>
        (await suppliers.GetAlternativesAsync(comparison.Results.Select(r => r.MaterialAlternativeId))).ToDictionary(a => a.Id);
}
