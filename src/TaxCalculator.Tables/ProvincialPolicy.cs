namespace TaxCalculator.Tables;

public class ProvincialPolicy
{
    public string ProvinceCode { get; set; }
    public RateTable BaseRates { get; set; }
    public decimal BasicPersonalAmount { get; set; }
    public decimal BasicCreditRate { get; set; }
    public bool HasSurtax { get; set; }
    public decimal? SurtaxThreshold1 { get; set; }
    public decimal? SurtaxRate1 { get; set; }
    public decimal? SurtaxThreshold2 { get; set; }
    public decimal? SurtaxRate2 { get; set; }
    public decimal EligibleDividendCreditRateOnGrossedUp { get; set; }
    public decimal NonEligibleDividendCreditRateOnGrossedUp { get; set; }
}
