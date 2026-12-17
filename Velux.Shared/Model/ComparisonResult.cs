using System.ComponentModel.DataAnnotations.Schema;

namespace Velux.Shared.Model;

// Resultatet for ét alternativ i en sammenligning.
// Tallene gemmes, så en gemt sammenligning viser det samme, når den åbnes igen.
public class ComparisonResult
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public bool IsBaseline { get; set; }

    // CO₂e i alt i tons for sammenligningens mængde.
    public decimal? TotalCO2e { get; set; }

    // Tons CO₂e sparet i forhold til baseline. Positiv = en besparelse.
    public decimal? CO2eSaved { get; set; }
    public decimal? CO2eSavedPercent { get; set; }

    // Merpris i DKK i forhold til baseline. Tom, hvis der mangler en pris.
    public decimal? ExtraCostDKK { get; set; }

    // DKK pr. tons CO₂e sparet. Tom for baseline, uden pris eller uden besparelse.
    public decimal? AbatementCost { get; set; }

    // Samlet teknisk status: Met, NotMet eller Unknown.
    public AssessmentStatus TechnicalStatus { get; set; } = AssessmentStatus.Unknown;

    public Guid ComparisonId { get; set; }
    public Guid MaterialAlternativeId { get; set; }
    public MaterialAlternative? MaterialAlternative { get; set; }

    // Resten vises kun på skærmen og gemmes ikke i databasen.
    [NotMapped] public decimal? EmissionFactor { get; set; }
    [NotMapped] public decimal? CO2ePerFunctionalUnit { get; set; }
    [NotMapped] public string? SourceType { get; set; }
    [NotMapped] public List<TechnicalAssessment> TechnicalAssessments { get; set; } = new();
}
