using Microsoft.EntityFrameworkCore;
using Velux.Api.Data;
using Velux.Shared.Model;

namespace Velux.Api.Services;

// Leverandører og deres materialer, priser, CO₂e-data og tekniske værdier.
public class SupplierService(AppDbContext db)
{
    // Alle leverandører. En Supplier Representative får kun sin egen (onlySupplierId).
    public Task<List<Supplier>> GetSuppliersAsync(Guid? onlySupplierId) =>
        db.Suppliers.AsNoTracking().Where(s => onlySupplierId == null || s.Id == onlySupplierId)
            .OrderBy(s => s.Name).ToListAsync();

    // Opretter eller retter en leverandør. To leverandører må ikke have samme navn.
    public async Task<(Supplier? Saved, List<string> Errors)> SaveSupplierAsync(Supplier input)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(input.Name)) errors.Add("The supplier needs a name.");
        if (string.IsNullOrWhiteSpace(input.Country)) errors.Add("The supplier needs a country.");
        else if (await db.Suppliers.AnyAsync(s => s.Name == input.Name.Trim() && s.Id != input.Id))
            errors.Add("A supplier with this name already exists.");
        if (errors.Count > 0) return (null, errors);

        var supplier = await db.Suppliers.FirstOrDefaultAsync(s => s.Id == input.Id);
        if (supplier is null)
        {
            supplier = new Supplier { Id = input.Id };
            db.Suppliers.Add(supplier);
        }
        supplier.Name = input.Name.Trim();
        supplier.Country = input.Country.Trim();
        await db.SaveChangesAsync();
        return (supplier, errors);
    }

    // Alle kategorier med deres tekniske krav.
    public Task<List<MaterialCategory>> GetCategoriesAsync() =>
        db.Categories.AsNoTracking().Include(c => c.Requirements).OrderBy(c => c.Name).ToListAsync();

    // En leverandørs materialer.
    public Task<List<MaterialAlternative>> GetSupplierAlternativesAsync(Guid supplierId) =>
        Query().Where(a => a.SupplierId == supplierId).OrderBy(a => a.Name).ToListAsync();

    // Alle materialer i en kategori. Bruges på sammenligningssiden.
    public Task<List<MaterialAlternative>> GetCategoryAlternativesAsync(Guid categoryId) =>
        Query().Where(a => a.MaterialCategoryId == categoryId).OrderBy(a => a.Name).ToListAsync();

    // Ét materiale.
    public Task<MaterialAlternative?> GetAlternativeAsync(Guid id) => Query().FirstOrDefaultAsync(a => a.Id == id);

    // Flere materialer ud fra deres id'er.
    public async Task<List<MaterialAlternative>> GetAlternativesAsync(IEnumerable<Guid> ids)
    {
        var list = ids.ToList();
        return await Query().Where(a => list.Contains(a.Id)).ToListAsync();
    }

    // Gemmer et materiale.
    // Nye CO₂e-værdier og priser tilføjes som nye versioner; de gamle bevares.
    // Ny CO₂e-data gemmes altid pr. kg, som Submitted og som Own number. Kun Sustainability kan ændre source type.
    public async Task<(MaterialAlternative? Saved, List<string> Errors)> SaveAlternativeAsync(MaterialAlternative input)
    {
        var existing = await db.Alternatives
            .Include(a => a.Prices).Include(a => a.CO2eData).Include(a => a.TechnicalSpecifications)
            .FirstOrDefaultAsync(a => a.Id == input.Id);

        // Find det, der er nyt i forhold til databasen, og omregn CO₂e til pr. kg.
        var newData = input.CO2eData.Where(d => existing?.CO2eData.All(x => x.Id != d.Id) ?? true).ToList();
        var newPrices = input.Prices.Where(p => existing?.Prices.All(x => x.Id != p.Id) ?? true).ToList();
        foreach (var d in newData) d.NormaliseUnit();

        var errors = await ValidateAsync(input, existing, newData, newPrices);
        if (errors.Count > 0) return (null, errors);

        // Opret materialet, hvis det er nyt, ellers ret navn og kategori.
        var alternative = existing ?? new MaterialAlternative { Id = input.Id, SupplierId = input.SupplierId };
        if (existing is null) db.Alternatives.Add(alternative);

        alternative.Name = input.Name.Trim();
        alternative.MaterialCategoryId = input.MaterialCategoryId;

        // Nye priser får næste versionsnummer og kobles til valutakursen for deres valuta.
        var rates = await db.ExchangeRates.AsNoTracking().ToListAsync();
        var priceVersion = alternative.NextPriceVersion();
        foreach (var price in newPrices)
        {
            var currency = price.Currency.Trim().ToUpperInvariant();
            db.Prices.Add(new Price
            {
                Id = price.Id, Amount = price.Amount, Currency = currency, Version = priceVersion++,
                ValidFrom = price.ValidFrom, MaterialAlternativeId = alternative.Id,
                ExchangeRateId = rates.FirstOrDefault(r => r.Currency == currency)?.Id
            });
        }

        // Nye CO₂e-værdier får næste versionsnummer og venter på review.
        var dataVersion = alternative.NextCO2eVersion();
        foreach (var data in newData)
            db.CO2eData.Add(new CO2eData
            {
                Id = data.Id, Value = data.Value, Version = dataVersion++,
                SourceType = CO2eData.OwnNumber, Status = CO2eData.Submitted,
                SubmittedDate = DateTimeOffset.Now, MaterialAlternativeId = alternative.Id
            });

        // Tekniske værdier overskrives (de har ingen versioner): fjern de slettede, ret eller tilføj resten.
        foreach (var old in alternative.TechnicalSpecifications.Where(s => input.TechnicalSpecifications.All(x => x.Id != s.Id)).ToList())
            db.TechnicalSpecifications.Remove(old);
        foreach (var spec in input.TechnicalSpecifications)
        {
            var target = alternative.TechnicalSpecifications.FirstOrDefault(s => s.Id == spec.Id);
            if (target is null)
            {
                target = new TechnicalSpecification { Id = spec.Id, MaterialAlternativeId = alternative.Id };
                db.TechnicalSpecifications.Add(target);
            }
            target.Property = spec.Property.Trim();
            target.Value = spec.Value;
            target.Unit = spec.Unit.Trim();
        }

        await db.SaveChangesAsync();
        return (await GetAlternativeAsync(alternative.Id), errors);
    }

    // Tjekker input. Ved fejl gemmes intet.
    private async Task<List<string>> ValidateAsync(MaterialAlternative input, MaterialAlternative? existing,
        List<CO2eData> newData, List<Price> newPrices)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(input.Name)) errors.Add("The material needs a name.");
        if (existing is not null && existing.SupplierId != input.SupplierId) errors.Add("The supplier of a material cannot be changed.");
        if (!await db.Suppliers.AnyAsync(s => s.Id == input.SupplierId)) errors.Add("Choose a supplier.");
        if (!await db.Categories.AnyAsync(c => c.Id == input.MaterialCategoryId)) errors.Add("Choose a material category.");

        if (newData.Any(d => d.Value <= 0)) errors.Add("CO₂e (kg CO₂e per kg) must be greater than 0.");
        if (existing is null && input.CO2eData.Count == 0) errors.Add("Enter CO₂e data for the material.");

        foreach (var p in newPrices)
        {
            if (p.Amount < 0) errors.Add("The price cannot be negative.");
            if (string.IsNullOrWhiteSpace(p.Currency)) errors.Add("The price needs a currency.");
        }

        if (input.TechnicalSpecifications.Any(s => string.IsNullOrWhiteSpace(s.Property)))
            errors.Add("Every technical specification needs a property name.");

        return errors.Distinct().ToList();
    }

    // Fælles forespørgsel, der henter et materiale med alt det, siderne skal vise.
    private IQueryable<MaterialAlternative> Query() =>
        db.Alternatives.AsNoTracking().AsSplitQuery()
            .Include(a => a.Supplier)
            .Include(a => a.Prices)
            .Include(a => a.CO2eData).ThenInclude(d => d.Documents)
            .Include(a => a.TechnicalSpecifications);
}
