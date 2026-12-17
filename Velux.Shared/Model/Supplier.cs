namespace Velux.Shared.Model;

// En leverandør, fx Norsk Hydro. Oprettes af Procurement.
public class Supplier
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Name { get; set; } = "";
    public string Country { get; set; } = "";

    // De materialer, leverandøren tilbyder.
    public List<MaterialAlternative> Alternatives { get; set; } = new();
}
