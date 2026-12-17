namespace Velux.Shared.Model;

// En version af prispræmien pr. tons for et materiale.
public class Price
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    // Præmien over markedsprisen, pr. tons.
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public int Version { get; set; } = 1;

    // Prisen bruges først fra denne dato.
    public DateOnly ValidFrom { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public Guid MaterialAlternativeId { get; set; }

    // Den valutakurs, prisen omregnes med. Tom ved priser i DKK.
    public Guid? ExchangeRateId { get; set; }
}
