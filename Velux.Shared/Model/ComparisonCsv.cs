using System.Globalization;
using System.Text;

namespace Velux.Shared.Model;

// Laver en CSV-fil af en sammenligning, som kan åbnes i Excel.
public static class ComparisonCsv
{
    // Dansk talformat med komma, så Excel læser tallene korrekt.
    private static readonly NumberFormatInfo Danish = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = "" };

    private static string N(decimal? value) => value?.ToString("0.##", Danish) ?? "";

    public static string Build(Comparison comparison)
    {
        var csv = new StringBuilder();
        csv.AppendLine($"Comparison;{comparison.Name}");
        csv.AppendLine($"Created;{comparison.CreatedDate:yyyy-MM-dd HH:mm}");
        csv.AppendLine($"Quantity (t);{N(comparison.QuantityTonnes)}");
        csv.AppendLine();

        // Én række pr. alternativ.
        csv.AppendLine("Alternative;Supplier;Baseline;Source type;kg CO2e/kg;Total CO2e (t);CO2e saved (t);CO2e saved (%);Extra cost (DKK);DKK per t CO2e saved;Technical");
        foreach (var r in comparison.Results)
        {
            csv.AppendLine(string.Join(";",
                r.MaterialAlternative?.Name, r.MaterialAlternative?.Supplier?.Name,
                r.IsBaseline ? "Yes" : "No", r.SourceType,
                N(r.EmissionFactor), N(r.TotalCO2e), N(r.CO2eSaved), N(r.CO2eSavedPercent),
                N(r.ExtraCostDKK), N(r.AbatementCost), r.TechnicalStatus));
        }

        return csv.ToString();
    }
}
