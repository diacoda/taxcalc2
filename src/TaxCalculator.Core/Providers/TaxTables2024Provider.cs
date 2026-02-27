using TaxCalculator.Tables;

namespace TaxCalculator.Core.Providers;

/// <summary>
/// 2024 Canadian federal and Ontario tax tables.
/// Source: CRA T1 General 2024, Ontario Schedule ON428.
/// </summary>
public sealed class TaxTables2024Provider : ITaxTablesProvider
{
    public static readonly ITaxTablesProvider Default = new TaxTables2024Provider();

    public TaxTables Get() => new()
    {
        TaxYear = 2024,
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
        // ── Federal 2024 ─────────────────────────────────────────────────
        Federal = new FederalPolicy
        {
            BaseRates = new RateTable
            {
                Brackets = [55_867m, 111_733m, 173_205m, 246_752m],
                Rates = [0.15m, 0.205m, 0.26m, 0.29m, 0.33m]
            },
            LowestRateForCredits = 0.15m,
            BpaMax = 15_705m,
            BpaMin = 14_156m,
            BpaPhaseoutStart = 173_205m,
            BpaPhaseoutEnd = 246_752m,

            // Age amount: $8,790; phases out at 15% above $42,335
            AgeAmountBase = 8_790m,
            AgeAmountReductionStart = 42_335m,
            AgeAmountReductionRate = 0.15m,

            PensionIncomeCreditRate = 0.15m,
            PensionIncomeCreditMax = 2_000m,

            EligibleDividendGrossUp = 1.38m,
            NonEligibleDividendGrossUp = 1.15m,
            FedEligibleDtcRateOnGrossedUp = 0.150198m,
            FedNonEligibleDtcRateOnGrossedUp = 0.090301m,

            CapitalGainsInclusion = 0.50m,
        },

        // ── Ontario 2024 ─────────────────────────────────────────────────
        // Brackets: 51,446 / 102,894 / 150,000 / 220,000 / top
        // Rates:   5.05% / 9.15% / 11.16% / 12.16% / 13.16%
        Provinces = new Dictionary<string, ProvincialPolicy>
        {
            ["ON"] = new ProvincialPolicy
            {
                ProvinceCode = "ON",
                BaseRates = new RateTable
                {
                    Brackets = [51_446m, 102_894m, 150_000m, 220_000m],
                    Rates = [0.0505m, 0.0915m, 0.1116m, 0.1216m, 0.1316m]
                },
                BasicPersonalAmount = 11_141m,
                BasicCreditRate = 0.0505m,

                // Ontario age amount: $5,994; phases out at 15% above $42,335
                AgeAmountBase = 6_054m,
                AgeAmountReductionStart = 45_068m,
                AgeAmountReductionRate = 0.15m,
                // TODO Maybe need to look at this more closely
                //AgeAmountFullPhaseoutThreshold = 85_428m,

                PensionIncomeCreditRate = 0.15m,
                PensionIncomeCreditMax = 2_000m,

                HasSurtax = true,
                SurtaxThreshold1 = 5_315m,
                SurtaxRate1 = 0.20m,
                SurtaxThreshold2 = 6_802m,
                SurtaxRate2 = 0.36m,

                // Ontario DTC on grossed-up amounts
                EligibleDividendCreditRateOnGrossedUp = 0.10m,
                NonEligibleDividendCreditRateOnGrossedUp = 0.032863m,  // 3.2863%
            },

            // ── British Columbia 2024 ────────────────────────────────────
            // Brackets: 45,654 / 91,310 / 104,835 / 127,299 / 172,602 / 240,716 / top
            // Rates: 5.06 / 7.70 / 10.50 / 12.29 / 14.70 / 16.80 / 20.50
            ["BC"] = new ProvincialPolicy
            {
                ProvinceCode = "BC",
                BaseRates = new RateTable
                {
                    Brackets = [45_654m, 91_310m, 104_835m, 127_299m, 172_602m, 240_716m],
                    Rates = [0.0506m, 0.077m, 0.105m, 0.1229m, 0.147m, 0.168m, 0.205m]
                },
                BasicPersonalAmount = 11_981m,
                BasicCreditRate = 0.0506m,

                AgeAmountBase = 5_020m,
                AgeAmountReductionStart = 41_288m,
                AgeAmountReductionRate = 0.15m,

                PensionIncomeCreditRate = 0.0506m,
                PensionIncomeCreditMax = 1_000m,

                HasSurtax = false,

                EligibleDividendCreditRateOnGrossedUp = 0.12m,
                NonEligibleDividendCreditRateOnGrossedUp = 0.0196m,
            }
        },

        // ── Payroll 2024 ─────────────────────────────────────────────────
        // CPP: exemption $3,500; YMPE $68,500; YAMPE $73,200; rates 5.95% / 4%
        // EI:  MIE $63,200; rate 1.66%
        Payroll = new PayrollPolicy
        {
            CppBasicExemption = 3_500m,
            Ympe = 68_500m,
            Yampe = 73_200m,
            CppEmployeeRate = 0.0595m,
            Cpp2EmployeeRate = 0.04m,
            EiMie = 63_200m,
            EiEmployeeRate = 0.0166m,
        },

        // ── OAS 2024 ─────────────────────────────────────────────────────
        OAS = new OasPolicy
        {
            Threshold = 90_997m,
            Rate = 0.15m,
        }
    };
}
