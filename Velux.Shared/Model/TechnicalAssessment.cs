namespace Velux.Shared.Model;

// Resultatet af ét teknisk krav for ét materiale.
// Vises på skærmen. Kun den samlede status gemmes.
public class TechnicalAssessment
{
    public Guid TechnicalRequirementId { get; set; }
    public string Property { get; set; } = "";
    public decimal RequiredValue { get; set; }
    public string Unit { get; set; } = "";
    public AssessmentStatus Status { get; set; } = AssessmentStatus.Unknown;

    // Samlet status for alle krav:
    // NotMet hvis ét krav ikke er opfyldt, ellers Unknown hvis en værdi mangler, ellers Met.
    public static AssessmentStatus Overall(List<TechnicalAssessment> assessments)
    {
        if (assessments.Count == 0) return AssessmentStatus.Unknown;
        if (assessments.Any(a => a.Status == AssessmentStatus.NotMet)) return AssessmentStatus.NotMet;
        if (assessments.Any(a => a.Status == AssessmentStatus.Unknown)) return AssessmentStatus.Unknown;
        return AssessmentStatus.Met;
    }
}
