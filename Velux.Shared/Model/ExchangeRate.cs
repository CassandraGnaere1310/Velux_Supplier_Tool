namespace Velux.Shared.Model;

// En valutakurs til DKK, fx 1 USD = 6,78 DKK. Vedligeholdes af administratoren.
public class ExchangeRate
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Currency { get; set; } = "";
    public decimal RateToDKK { get; set; }
}
