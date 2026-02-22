using TaxCalculator.Tables;

namespace TaxCalculator.Core.Providers;

/// <summary>
/// In-memory 2025 tax tables for Canada (federal) and ON / BC,
/// plus CPP/EI and OAS settings. Intended as a safe default/fallback
/// when JSON is unavailable.
/// </summary>
public sealed class TaxTables2025Provider : ITaxTablesProvider
{
    public static readonly ITaxTablesProvider Default = new TaxTables2025Provider();

    public TaxTables Get()
    {
        // ---------- Federal (2025) ----------
        // Brackets: 57,375; 114,750; 177,882; 253,414; top
        // Rates:   14.5%, 20.5%, 26%, 29%, 33%
        var fed = new FederalPolicy
        {
            BaseRates = new RateTable
            {
                Brackets = new[] { 57375m, 114750m, 177882m, 253414m },
                Rates = new[] { 0.145m, 0.205m, 0.26m, 0.29m, 0.33m }
            },
            LowestRateForCredits = 0.145m,  // effective for 2025
            // BPA (enhanced): max 16,129 ≤ 177,882; min 14,538 ≥ 253,414; linear between
            BpaMin = 14538m,
            BpaMax = 16129m,
            BpaPhaseoutStart = 177882m,
            BpaPhaseoutEnd = 253414m,
            // Age amount: base 9,028; reduction 15% over 45,522; credit at lowest rate
            AgeAmountBase = 9028m,
            AgeAmountReductionStart = 45522m,
            AgeAmountReductionRate = 0.15m,
            // Dividends: gross-ups 38% / 15%; federal DTC rates on grossed-up amounts
            EligibleDividendGrossUp = 1.38m,
            NonEligibleDividendGrossUp = 1.15m,
            FedEligibleDtcRateOnGrossedUp = 0.150198m,
            FedNonEligibleDtcRateOnGrossedUp = 0.090301m,
            // Capital gains inclusion
            CapitalGainsInclusion = 0.50m
        };

        // ---------- Ontario (2025) ----------
        // Brackets: 52,886; 105,775; 150,000; 220,000; top
        // Rates:   5.05, 9.15, 11.16, 12.16, 13.16
        var on = new ProvincialPolicy
        {
            ProvinceCode = "ON",
            BaseRates = new RateTable
            {
                Brackets = new[] { 52886m, 105775m, 150000m, 220000m },
                Rates = new[] { 0.0505m, 0.0915m, 0.1116m, 0.1216m, 0.1316m }
            },
            BasicPersonalAmount = 12747m,
            BasicCreditRate = 0.0505m,
            HasSurtax = true,
            SurtaxThreshold1 = 5710.00m,
            SurtaxRate1 = 0.20m,
            SurtaxThreshold2 = 7307.00m,
            SurtaxRate2 = 0.36m,
            // Dividend credits on grossed-up amounts
            EligibleDividendCreditRateOnGrossedUp = 0.10m,
            NonEligibleDividendCreditRateOnGrossedUp = 0.029863m
        };

        // ---------- British Columbia (2025) ----------
        // Brackets: 49,279; 98,560; 113,158; 137,407; 186,306; 259,829; top
        // Rates:   5.06, 7.70, 10.50, 12.29, 14.70, 16.80, 20.50
        var bc = new ProvincialPolicy
        {
            ProvinceCode = "BC",
            BaseRates = new RateTable
            {
                Brackets = new[] { 49279m, 98560m, 113158m, 137407m, 186306m, 259829m },
                Rates = new[] { 0.0506m, 0.077m, 0.105m, 0.1229m, 0.147m, 0.168m, 0.205m }
            },
            BasicPersonalAmount = 12932m,
            BasicCreditRate = 0.0506m,
            HasSurtax = false,
            SurtaxThreshold1 = null,
            SurtaxRate1 = null,
            SurtaxThreshold2 = null,
            SurtaxRate2 = null,
            // Dividend credits on grossed-up amounts
            EligibleDividendCreditRateOnGrossedUp = 0.12m,
            NonEligibleDividendCreditRateOnGrossedUp = 0.0196m
        };

        // ---------- Payroll / Social (2025) ----------
        // CPP: exemption 3,500; YMPE 71,300; YAMPE 81,200; rates 5.95% / 4.00% (employee)
        // EI:  MIE 65,700; employee rate 1.64% (outside QC)
        var payroll = new PayrollPolicy
        {
            CppBasicExemption = 3500.00m,
            Ympe = 71300.00m,
            Yampe = 81200.00m,
            CppEmployeeRate = 0.0595m,
            Cpp2EmployeeRate = 0.04m,
            EiMie = 65700.00m,
            EiEmployeeRate = 0.0164m
        };

        // ---------- OAS (2025 income year) ----------
        var oas = new OasPolicy
        {
            Threshold = 93454.00m,
            Rate = 0.15m
        };

        var provinces = new Dictionary<string, ProvincialPolicy>
        {
            ["ON"] = on,
            ["BC"] = bc
        };

        return new TaxTables
        {
            Federal = fed,
            Provinces = provinces,
            Payroll = payroll,
            OAS = oas
        };
    }
}
