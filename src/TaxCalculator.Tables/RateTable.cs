namespace TaxCalculator.Tables;

/// <summary>
/// Progressive tax bracket table.
/// Brackets = upper bounds of each band except the top.
/// Rates has one more entry than Brackets.
/// </summary>
public sealed class RateTable
{
    public decimal[] Brackets { get; init; } = [];
    public decimal[] Rates    { get; init; } = [];
}
