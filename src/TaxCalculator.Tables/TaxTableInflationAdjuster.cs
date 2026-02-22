namespace TaxCalculator.Tables;

public static class TaxTableInflationAdjuster
{
    public static TaxTables ApplyFixedRate(TaxTables original, decimal rate)
    {
        return ApplyInflation(original, 1 + rate / 100);
    }

    public static TaxTables ApplyCpi(TaxTables original, decimal cpiMultiplier)
    {
        return ApplyInflation(original, cpiMultiplier);
    }

    private static TaxTables ApplyInflation(TaxTables original, decimal multiplier)
    {
        var adjustedFederal = new FederalPolicy
        {
            BpaMax = original.Federal.BpaMax * multiplier,
            BpaMin = original.Federal.BpaMin * multiplier,
            BpaPhaseoutStart = original.Federal.BpaPhaseoutStart * multiplier,
            BpaPhaseoutEnd = original.Federal.BpaPhaseoutEnd * multiplier,
            AgeAmountBase = original.Federal.AgeAmountBase * multiplier,
            AgeAmountReductionStart = original.Federal.AgeAmountReductionStart * multiplier,
            LowestRateForCredits = original.Federal.LowestRateForCredits,
            EligibleDividendGrossUp = original.Federal.EligibleDividendGrossUp,
            NonEligibleDividendGrossUp = original.Federal.NonEligibleDividendGrossUp,
            FedEligibleDtcRateOnGrossedUp = original.Federal.FedEligibleDtcRateOnGrossedUp,
            FedNonEligibleDtcRateOnGrossedUp = original.Federal.FedNonEligibleDtcRateOnGrossedUp,
            CapitalGainsInclusion = original.Federal.CapitalGainsInclusion,
            BaseRates = new RateTable
            {
                Brackets = original.Federal.BaseRates.Brackets.Select(b => b * multiplier).ToArray(),
                Rates = original.Federal.BaseRates.Rates
            }
        };

        var adjustedProvinces = new Dictionary<string, ProvincialPolicy>();
        foreach (var kvp in original.Provinces)
        {
            adjustedProvinces[kvp.Key] = new ProvincialPolicy
            {
                ProvinceCode = kvp.Value.ProvinceCode,
                BasicPersonalAmount = kvp.Value.BasicPersonalAmount * multiplier,
                BasicCreditRate = kvp.Value.BasicCreditRate,
                HasSurtax = kvp.Value.HasSurtax,
                SurtaxThreshold1 = kvp.Value.SurtaxThreshold1.HasValue ? kvp.Value.SurtaxThreshold1 * multiplier : null,
                SurtaxRate1 = kvp.Value.SurtaxRate1,
                SurtaxThreshold2 = kvp.Value.SurtaxThreshold2.HasValue ? kvp.Value.SurtaxThreshold2 * multiplier : null,
                SurtaxRate2 = kvp.Value.SurtaxRate2,
                EligibleDividendCreditRateOnGrossedUp = kvp.Value.EligibleDividendCreditRateOnGrossedUp,
                NonEligibleDividendCreditRateOnGrossedUp = kvp.Value.NonEligibleDividendCreditRateOnGrossedUp,
                BaseRates = new RateTable
                {
                    Brackets = kvp.Value.BaseRates.Brackets.Select(b => b * multiplier).ToArray(),
                    Rates = kvp.Value.BaseRates.Rates
                }
            };
        }

        var adjustedOAS = new OasPolicy
        {
            Threshold = original.OAS.Threshold * multiplier,
            Rate = original.OAS.Rate
        };

        var adjustedPayroll = new PayrollPolicy
        {
            Ympe = original.Payroll.Ympe * multiplier,
            Yampe = original.Payroll.Yampe * multiplier,
            CppBasicExemption = original.Payroll.CppBasicExemption * multiplier,
            CppEmployeeRate = original.Payroll.CppEmployeeRate,
            Cpp2EmployeeRate = original.Payroll.Cpp2EmployeeRate,
            EiMie = original.Payroll.EiMie * multiplier,
            EiEmployeeRate = original.Payroll.EiEmployeeRate
        };

        return new TaxTables
        {
            Federal = adjustedFederal,
            Provinces = adjustedProvinces,
            OAS = adjustedOAS,
            Payroll = adjustedPayroll
        };
    }
}
