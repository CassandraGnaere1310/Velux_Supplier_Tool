using Velux.Shared.Model;

namespace Velux.Api.Services;

// Hele beregningen i én klasse uden databaseadgang, så den kan unit-testes mod regnearket.
// Klassen er en Pure Fabrication (GRASP). Den regner i fire trin.
public class ComparisonCalculator
{
    // Beregner alle resultater i sammenligningen. Returnerer en liste med fejl; tom liste = ingen fejl.
    public List<string> Calculate(Comparison comparison,
        Dictionary<Guid, MaterialAlternative> alternatives,
        List<TechnicalRequirement> requirements,
        Dictionary<string, decimal> dkkPerCurrency,
        decimal kgPerFunctionalUnit)
    {
        // Trin 1: Valider input.
        var errors = new List<string>();
        if (comparison.Results.Count < 2) errors.Add("Add at least two alternatives (one of them is the baseline).");
        if (comparison.QuantityTonnes <= 0) errors.Add("The quantity must be greater than 0.");
        if (comparison.Results.Count > 0 && comparison.Results.Count(r => r.IsBaseline) != 1) errors.Add("Choose one baseline.");
        if (alternatives.Values.Select(a => a.MaterialCategoryId).Distinct().Count() > 1)
            errors.Add("All alternatives must belong to the same material category.");

        // Trin 2 og 3: Find den godkendte CO₂e-værdi og den gyldige pris for hvert alternativ.
        // Et alternativ uden godkendte data kan ikke sammenlignes.
        var co2e = new Dictionary<Guid, CO2eData>();
        var prices = new Dictionary<Guid, Price?>();
        foreach (var result in comparison.Results)
        {
            if (!alternatives.TryGetValue(result.MaterialAlternativeId, out var alternative))
            {
                errors.Add("An alternative in the comparison no longer exists.");
                continue;
            }

            var data = alternative.CurrentCO2eData();
            if (data is null)
            {
                errors.Add($"{alternative.Name} is not comparable: no approved CO₂e data.");
                continue;
            }

            var price = alternative.CurrentPrice();
            if (price is not null && !dkkPerCurrency.ContainsKey(price.Currency))
                errors.Add($"{alternative.Name}: no exchange rate for {price.Currency}.");

            co2e[result.Id] = data;
            prices[result.Id] = price;
        }

        if (errors.Count > 0) return errors.Distinct().ToList();

        // Trin 4: Beregn resultaterne.
        var baseline = comparison.Baseline!;
        var baseValue = co2e[baseline.Id].Value;
        var basePremium = PremiumInDkk(prices[baseline.Id], dkkPerCurrency);
        var quantity = comparison.QuantityTonnes;

        foreach (var result in comparison.Results)
        {
            var alternative = alternatives[result.MaterialAlternativeId];
            var value = co2e[result.Id].Value;
            var premium = PremiumInDkk(prices[result.Id], dkkPerCurrency);

            // CO₂e. Kg CO₂e pr. kg er det samme som tons CO₂e pr. tons.
            result.EmissionFactor = value;
            result.SourceType = co2e[result.Id].SourceType;
            result.CO2ePerFunctionalUnit = value * kgPerFunctionalUnit;
            result.TotalCO2e = quantity * value;
            result.CO2eSaved = quantity * (baseValue - value);
            result.CO2eSavedPercent = baseValue > 0 ? (baseValue - value) / baseValue * 100 : null;

            // Merpris i DKK. Mangler en pris, kan merprisen ikke beregnes.
            result.ExtraCostDKK = premium is null || basePremium is null ? null : quantity * (premium - basePremium);

            // Pris pr. tons CO₂e sparet. Kun når der er en pris og en besparelse (ingen division med 0).
            result.AbatementCost = null;
            if (!result.IsBaseline && result.ExtraCostDKK is decimal cost && result.CO2eSaved > 0)
                result.AbatementCost = cost / result.CO2eSaved;

            // Teknisk tjek: ét resultat pr. krav og én samlet status.
            result.TechnicalAssessments = requirements.Select(r => new TechnicalAssessment
            {
                TechnicalRequirementId = r.Id,
                Property = r.Property,
                RequiredValue = r.RequiredValue,
                Unit = r.Unit,
                Status = r.Check(FindSpecification(alternative, r.Property))
            }).ToList();
            result.TechnicalStatus = TechnicalAssessment.Overall(result.TechnicalAssessments);
        }

        return errors;
    }

    // Prisen omregnet til DKK pr. tons. Tom, hvis der ikke er en pris.
    private static decimal? PremiumInDkk(Price? price, Dictionary<string, decimal> dkkPerCurrency) =>
        price is null ? null : price.Amount * dkkPerCurrency[price.Currency];

    // Finder materialets værdi for et krav ud fra navnet, fx "Tensile strength Rm".
    private static TechnicalSpecification? FindSpecification(MaterialAlternative alternative, string property) =>
        alternative.TechnicalSpecifications.FirstOrDefault(s =>
            string.Equals(s.Property.Trim(), property.Trim(), StringComparison.OrdinalIgnoreCase));
}
