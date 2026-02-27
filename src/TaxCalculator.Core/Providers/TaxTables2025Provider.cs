using TaxCalculator.Tables;

namespace TaxCalculator.Core.Providers;

/// <summary>
/// 2025 Canadian federal and Ontario / BC tax tables.
/// Source: CRA indexed amounts, Ontario Budget 2025.
/// </summary>
public sealed class TaxTables2025Provider : ITaxTablesProvider
{
    public static readonly ITaxTablesProvider Default = new TaxTables2025Provider();

    public TaxTables Get() => new()
    {
        TaxYear = 2025,
        OntarioHealthPremium = new OntarioHealthPremiumPolicy
        {
            Thresholds = new[]
            {
                20_000m,
                36_000m,
                48_000m,
                72_000m,
                200_000m
            },
            MaxPremiums = new[]
            {
                0m,
                300m,
                450m,
                600m,
                750m,
                900m
            }
        },

        // ── Federal 2025 ─────────────────────────────────────────────────
        // Brackets: 57,375 / 114,750 / 177,882 / 253,414 / top
        // Rates:   14.5% / 20.5% / 26% / 29% / 33%
        Federal = new FederalPolicy
        {
            BaseRates = new RateTable
            {
                Brackets = [57_375m, 114_750m, 177_882m, 253_414m],
                Rates = [0.145m, 0.205m, 0.26m, 0.29m, 0.33m]
            },
            LowestRateForCredits = 0.145m,
            // BPA: $16,129 below $177,882; tapers to $14,538 at $253,414
            BpaMax = 16_129m,
            BpaMin = 14_538m,
            BpaPhaseoutStart = 177_882m,
            BpaPhaseoutEnd = 253_414m,

            AgeAmountBase = 9_028m,
            AgeAmountReductionStart = 45_522m,
            AgeAmountReductionRate = 0.15m,

            PensionIncomeCreditRate = 0.145m,
            PensionIncomeCreditMax = 2_000m,

            EligibleDividendGrossUp = 1.38m,
            NonEligibleDividendGrossUp = 1.15m,
            FedEligibleDtcRateOnGrossedUp = 0.150198m,
            FedNonEligibleDtcRateOnGrossedUp = 0.090301m,

            CapitalGainsInclusion = 0.50m,
        },

        Provinces = new Dictionary<string, ProvincialPolicy>
        {
            // ── Ontario 2025 ─────────────────────────────────────────────
            ["ON"] = new ProvincialPolicy
            {
                ProvinceCode = "ON",
                BaseRates = new RateTable
                {
                    Brackets = [52_886m, 105_775m, 150_000m, 220_000m],
                    Rates = [0.0505m, 0.0915m, 0.1116m, 0.1216m, 0.1316m]
                },
                BasicPersonalAmount = 12_747m,
                BasicCreditRate = 0.0505m,

                AgeAmountBase = 6_154m,
                AgeAmountReductionStart = 43_906m,
                AgeAmountReductionRate = 0.15m,

                PensionIncomeCreditRate = 0.15m,
                PensionIncomeCreditMax = 2_000m,

                HasSurtax = true,
                SurtaxThreshold1 = 5_710m,
                SurtaxRate1 = 0.20m,
                SurtaxThreshold2 = 7_307m,
                SurtaxRate2 = 0.36m,

                EligibleDividendCreditRateOnGrossedUp = 0.10m,
                NonEligibleDividendCreditRateOnGrossedUp = 0.029863m,
            },

            // ── British Columbia 2025 ────────────────────────────────────
            ["BC"] = new ProvincialPolicy
            {
                ProvinceCode = "BC",
                BaseRates = new RateTable
                {
                    Brackets = [49_279m, 98_560m, 113_158m, 137_407m, 186_306m, 259_829m],
                    Rates = [0.0506m, 0.077m, 0.105m, 0.1229m, 0.147m, 0.168m, 0.205m]
                },
                BasicPersonalAmount = 12_932m,
                BasicCreditRate = 0.0506m,

                AgeAmountBase = 5_177m,
                AgeAmountReductionStart = 42_472m,
                AgeAmountReductionRate = 0.15m,

                PensionIncomeCreditRate = 0.0506m,
                PensionIncomeCreditMax = 1_000m,

                HasSurtax = false,

                EligibleDividendCreditRateOnGrossedUp = 0.12m,
                NonEligibleDividendCreditRateOnGrossedUp = 0.0196m,
            }
        },

        // ── Payroll 2025 ─────────────────────────────────────────────────
        Payroll = new PayrollPolicy
        {
            CppBasicExemption = 3_500m,
            Ympe = 71_300m,
            Yampe = 81_200m,
            CppEmployeeRate = 0.0595m,
            Cpp2EmployeeRate = 0.04m,
            EiMie = 65_700m,
            EiEmployeeRate = 0.0164m,
        },

        OAS = new OasPolicy
        {
            Threshold = 93_454m,
            Rate = 0.15m,
        }
    };
}
