namespace TaxCalculator.Tables;

public class RateTable
{
    public decimal[] Brackets { get; set; } = Array.Empty<decimal>();
    public decimal[] Rates { get; set; } = Array.Empty<decimal>();
}
