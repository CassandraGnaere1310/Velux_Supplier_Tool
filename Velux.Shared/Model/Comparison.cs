using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace Velux.Shared.Model;

// En sammenligning af alternativer for én mængde mod én baseline.
public class Comparison
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Name { get; set; } = "";
    public DateTimeOffset CreatedDate { get; set; } = DateTimeOffset.Now;
    public decimal QuantityTonnes { get; set; }

    // Den bruger, der gemte sammenligningen.
    public Guid UserId { get; set; }

    // Ét resultat pr. alternativ. Præcis ét af dem er baseline.
    public List<ComparisonResult> Results { get; set; } = new();

    // Det resultat, der er baseline.
    [NotMapped, JsonIgnore] public ComparisonResult? Baseline => Results.FirstOrDefault(r => r.IsBaseline);

    // Tilføjer et alternativ. Det første, der tilføjes, bliver baseline.
    public void AddResult(ComparisonResult result)
    {
        result.ComparisonId = Id;
        result.IsBaseline = Results.Count == 0;
        Results.Add(result);
    }

    // Fjerner et alternativ. Fjernes baseline, bliver det næste alternativ baseline.
    public void RemoveResult(Guid resultId)
    {
        var removed = Results.FirstOrDefault(r => r.Id == resultId);
        if (removed is null) return;
        Results.Remove(removed);
        if (removed.IsBaseline && Results.Count > 0) Results[0].IsBaseline = true;
    }

    // Gør ét resultat til baseline og alle andre til almindelige alternativer.
    public void SelectBaseline(Guid resultId)
    {
        if (Results.All(r => r.Id != resultId)) return;
        foreach (var r in Results) r.IsBaseline = r.Id == resultId;
    }
}
