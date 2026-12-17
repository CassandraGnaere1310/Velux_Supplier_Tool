using System.Text.Json.Serialization;

namespace Velux.Shared.Model;

// En materialekategori, fx aluminium.
// Kategorien bestemmer den funktionelle enhed, så alle alternativer sammenlignes på samme grundlag.
public class MaterialCategory
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Name { get; set; } = "";

    // Den funktionelle enhed, fx "m² roof window".
    public string FunctionalUnit { get; set; } = "";

    // Kg materiale pr. funktionel enhed, fx 4,14 kg aluminium pr. m² vindue.
    public decimal KgPerFunctionalUnit { get; set; }

    // De tekniske krav, som alle materialer i kategorien skal opfylde.
    public List<TechnicalRequirement> Requirements { get; set; } = new();

    // Sendes ikke med i JSON, så svaret ikke bliver unødigt stort.
    [JsonIgnore] public List<MaterialAlternative> Alternatives { get; set; } = new();
}
