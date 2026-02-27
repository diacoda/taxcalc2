namespace TaxCalculator.Tables;

public sealed class ProvincialPolicy
{
    public string ProvinceCode { get; init; } = string.Empty;
    public RateTable BaseRates { get; init; } = new();

    // Basic personal amount credit
    public decimal BasicPersonalAmount { get; init; }
    public decimal BasicCreditRate     { get; init; }

    // Age amount (65+)
    public decimal AgeAmountBase           { get; init; }
    public decimal AgeAmountReductionStart { get; init; }
    public decimal AgeAmountReductionRate  { get; init; }

    // Pension income credit
    public decimal PensionIncomeCreditRate { get; init; }
    public decimal PensionIncomeCreditMax  { get; init; }

    // Ontario surtax (optional)
    public bool     HasSurtax       { get; init; }
    public decimal? SurtaxThreshold1 { get; init; }
    public decimal? SurtaxRate1      { get; init; }
    public decimal? SurtaxThreshold2 { get; init; }
    public decimal? SurtaxRate2      { get; init; }

    // Dividend credits on grossed-up amounts
    public decimal EligibleDividendCreditRateOnGrossedUp    { get; init; }
    public decimal NonEligibleDividendCreditRateOnGrossedUp { get; init; }
}
