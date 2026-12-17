using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace Velux.Shared.Model;

// Et dokument (EPD, LCA eller PCF), der er uploadet til én CO₂e-værdi.
public class Document
{
    public static readonly string[] Types = ["EPD", "LCA", "PCF"];

    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Type { get; set; } = "";
    public string FileName { get; set; } = "";
    public DateOnly UploadDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public Guid CO2eDataId { get; set; }

    // Filen gemmes på disken som {Id}{filtype}, fx "0193….pdf". Gemmes ikke i databasen.
    [NotMapped, JsonIgnore] public string StoredFileName => Id + Path.GetExtension(FileName);
}
