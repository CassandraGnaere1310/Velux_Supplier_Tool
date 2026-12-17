namespace Velux.Shared.Model;

// Et minimumskrav, fx trækstyrke mindst 215 MPa.
// Klassen er Information Expert for det tekniske tjek, fordi den kender kravet.
public class TechnicalRequirement
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Property { get; set; } = "";
    public decimal RequiredValue { get; set; }
    public string Unit { get; set; } = "";

    public Guid MaterialCategoryId { get; set; }

    // Tjekker en værdi mod kravet:
    // på eller over kravet = Met, under = NotMet, ingen værdi = Unknown.
    public AssessmentStatus Check(TechnicalSpecification? specification)
    {
        if (specification?.Value is not decimal value) return AssessmentStatus.Unknown;
        return value >= RequiredValue ? AssessmentStatus.Met : AssessmentStatus.NotMet;
    }
}
