namespace Velux.Shared.Model;

// En dokumenteret teknisk værdi for et materiale, fx trækstyrke 215 MPa.
public class TechnicalSpecification
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Property { get; set; } = "";

    // Tom, hvis leverandøren ikke har oplyst en værdi. Så bliver tjekket "unknown".
    public decimal? Value { get; set; }
    public string Unit { get; set; } = "";

    public Guid MaterialAlternativeId { get; set; }
}
