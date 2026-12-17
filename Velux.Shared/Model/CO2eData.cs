using System.ComponentModel.DataAnnotations.Schema;

namespace Velux.Shared.Model;

// En version af en CO₂e-værdi (A1–A3) for et materiale.
// Værdien gemmes altid som kg CO₂e pr. kg. En ændring gemmes som en ny version.
public class CO2eData
{
    // De tre source types.
    public const string Verified = "Verified document";
    public const string OwnNumber = "Own number";
    public const string IndustryAverage = "Industry average";
    public static readonly string[] SourceTypes = [Verified, OwnNumber, IndustryAverage];

    // De enheder, leverandøren kan indtaste i.
    public const string PerKg = "kg CO2e/kg";
    public const string PerTonne = "kg CO2e/t";
    public static readonly string[] InputUnits = [PerKg, PerTonne];

    // Status i review.
    public const string Submitted = "Submitted";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";

    public Guid Id { get; set; } = Guid.CreateVersion7();
    public decimal Value { get; set; }
    public string SourceType { get; set; } = OwnNumber;
    public string Status { get; set; } = Submitted;
    public int Version { get; set; } = 1;
    public string RejectionReason { get; set; } = "";
    public DateTimeOffset SubmittedDate { get; set; } = DateTimeOffset.Now;
    public DateTimeOffset? ReviewedDate { get; set; }

    public Guid MaterialAlternativeId { get; set; }

    // Den Sustainability-medarbejder, der godkendte eller afviste værdien.
    public Guid? ReviewedByUserId { get; set; }

    // De dokumenter (EPD, LCA, PCF), der hører til værdien.
    public List<Document> Documents { get; set; } = new();

    // Den enhed, værdien blev indtastet i. Bruges kun ved indtastning og gemmes ikke.
    [NotMapped] public string InputUnit { get; set; } = PerKg;

    // En værdi må kun være "Verified document", hvis der er uploadet et dokument.
    public static bool CanBeVerified(string sourceType, bool hasDocument) => sourceType != Verified || hasDocument;

    // Omregner en værdi pr. tons til pr. kg, så enhederne aldrig blandes.
    public void NormaliseUnit()
    {
        if (InputUnit == PerTonne) Value /= 1000m;
        InputUnit = PerKg;
    }
}
