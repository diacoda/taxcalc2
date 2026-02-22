namespace TaxCalculator.Tables;

public class FederalPolicy
{
    public RateTable BaseRates { get; set; }
    public decimal LowestRateForCredits { get; set; }
    public decimal BpaMin { get; set; }
    public decimal BpaMax { get; set; }
    public decimal BpaPhaseoutStart { get; set; }
    public decimal BpaPhaseoutEnd { get; set; }
    public decimal AgeAmountBase { get; set; }
    public decimal AgeAmountReductionStart { get; set; }
    public decimal AgeAmountReductionRate { get; set; }
    public decimal EligibleDividendGrossUp { get; set; }
    public decimal NonEligibleDividendGrossUp { get; set; }
    public decimal FedEligibleDtcRateOnGrossedUp { get; set; }
    public decimal FedNonEligibleDtcRateOnGrossedUp { get; set; }
    public decimal CapitalGainsInclusion { get; set; }
}
