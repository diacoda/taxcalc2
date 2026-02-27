namespace TaxCalculator.Tables;

public sealed class FederalPolicy
{
    public RateTable BaseRates { get; init; } = new();

    // Basic personal amount (BPA) — may have phaseout for high incomes
    public decimal BpaMax           { get; init; }   // full amount (low income)
    public decimal BpaMin           { get; init; }   // reduced amount (high income)
    public decimal BpaPhaseoutStart { get; init; }   // 0 = no phaseout
    public decimal BpaPhaseoutEnd   { get; init; }

    // Lowest marginal rate used to convert non-refundable credit amounts
    public decimal LowestRateForCredits { get; init; }

    // Age amount (65+)
    public decimal AgeAmountBase           { get; init; }
    public decimal AgeAmountReductionStart { get; init; }
    public decimal AgeAmountReductionRate  { get; init; }

    // Pension income credit: 15% × first $2,000 eligible pension
    public decimal PensionIncomeCreditRate { get; init; }   // 0.15
    public decimal PensionIncomeCreditMax  { get; init; }   // 2000

    // Dividend parameters
    public decimal EligibleDividendGrossUp              { get; init; }  // 1.38
    public decimal NonEligibleDividendGrossUp           { get; init; }  // 1.15
    public decimal FedEligibleDtcRateOnGrossedUp        { get; init; }  // 0.150198
    public decimal FedNonEligibleDtcRateOnGrossedUp     { get; init; }  // 0.090301

    // Capital gains
    public decimal CapitalGainsInclusion { get; init; }  // 0.50
}
