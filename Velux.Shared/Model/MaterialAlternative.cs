namespace Velux.Shared.Model;

// Et bestemt produkt fra en bestemt leverandør i en kategori, fx Hydro REDUXA 4.0.
// Baselines (EU-forbrugsmix og VELUX' nuværende mix) er også materialealternativer.
public class MaterialAlternative
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Name { get; set; } = "";

    public Guid SupplierId { get; set; }
    public Supplier? Supplier { get; set; }

    public Guid MaterialCategoryId { get; set; }
    public MaterialCategory? Category { get; set; }

    // Alle versioner gemmes, så hvert tal kan spores.
    public List<Price> Prices { get; set; } = new();
    public List<CO2eData> CO2eData { get; set; } = new();
    public List<TechnicalSpecification> TechnicalSpecifications { get; set; } = new();

    // Den nyeste pris, der gælder på datoen. En pris med fremtidig dato bruges ikke endnu.
    public Price? CurrentPrice(DateOnly? date = null)
    {
        var day = date ?? DateOnly.FromDateTime(DateTime.Today);
        return Prices.Where(p => p.ValidFrom <= day)
            .OrderByDescending(p => p.ValidFrom).ThenByDescending(p => p.Version)
            .FirstOrDefault();
    }

    // Den nyeste godkendte CO₂e-version. Kun godkendte data bruges i beregningen.
    public CO2eData? CurrentCO2eData() =>
        CO2eData.Where(d => d.Status == Model.CO2eData.Approved)
            .OrderByDescending(d => d.Version)
            .FirstOrDefault();

    // Source type for den godkendte værdi, fx "Verified document".
    public string? DataSource() => CurrentCO2eData()?.SourceType;

    // Den nyeste version uanset status. Bruges på leverandørens side.
    public CO2eData? NewestCO2eData() => CO2eData.OrderByDescending(d => d.Version).FirstOrDefault();

    // Versionsnummeret til næste nye CO₂e-værdi eller pris.
    public int NextCO2eVersion() => CO2eData.Count == 0 ? 1 : CO2eData.Max(d => d.Version) + 1;
    public int NextPriceVersion() => Prices.Count == 0 ? 1 : Prices.Max(p => p.Version) + 1;
}
