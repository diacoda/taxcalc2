namespace TaxCalculator.Tables;

public sealed class OasPolicy
{
    public decimal Threshold { get; init; }  // Net income at which clawback starts
    public decimal Rate      { get; init; }  // 0.15
}
