using TaxCalculator.Tables;

namespace TaxCalculator.Core;

/// <summary>
/// Pure stateless Canadian personal tax calculator.
/// Implements CRA Schedule 1 methodology: tax is computed on full net income,
/// then non-refundable credits are subtracted (each credit = amount × lowest_rate).
///
/// Supported provinces: ON, BC.
/// Supported tax year tables: 2024, 2025.
/// </summary>
public static class TaxCalculator
{
    // =====================================================================
    //  Public entry point
    // =====================================================================

    public static TaxResult Calculate(TaxInput inp, TaxTables tables)
    {
        ArgumentNullException.ThrowIfNull(inp);
        ArgumentNullException.ThrowIfNull(tables);

        var fed = tables.Federal;
        var prov = GetProvincePolicy(inp.Province, tables);

        // ── (1) Income aggregation ──────────────────────────────────────
        decimal grossedUpEligible = inp.EligibleDividends * fed.EligibleDividendGrossUp;
        decimal grossedUpNonElig = inp.NonEligibleDividends * fed.NonEligibleDividendGrossUp;
        decimal taxableCapGain = inp.ActualCapitalGain * fed.CapitalGainsInclusion;

        decimal totalIncome =
            inp.EmploymentIncome +
            inp.RrifWithdrawal +
            inp.DbPension +
            inp.CppBenefits +
            inp.OasReceived +
            grossedUpEligible +
            grossedUpNonElig +
            taxableCapGain +
            inp.InterestIncome +
            inp.ForeignIncome +
            inp.PensionSplitReceived;

        // ── (2) Net income (Line 23600) ─────────────────────────────────
        // Deductions: RRSP, pension split transferred out
        decimal netIncome = Math.Max(0m,
            totalIncome - inp.RrspContribution - inp.PensionSplitTransferOut);

        decimal taxableIncome = netIncome;  // Phase 1: same as net income

        // ── (3) Federal tax ─────────────────────────────────────────────
        decimal fedBase = ProgressiveTax(taxableIncome, fed.BaseRates);

        decimal fedBpaAmount = ComputeFederalBpa(netIncome, fed);
        decimal fedBpaCredit = fedBpaAmount * fed.LowestRateForCredits;

        decimal fedAgeAmount = AgeAmount(inp.Age, netIncome,
                                    fed.AgeAmountBase, fed.AgeAmountReductionStart, fed.AgeAmountReductionRate);
        decimal fedAgeCredit = fedAgeAmount * fed.LowestRateForCredits;

        // Pension income credit — which sources qualify?
        decimal eligiblePensionForCredit = EligiblePensionIncome(inp, inp.Age);

        decimal pensionCreditBase = Math.Min(eligiblePensionForCredit, fed.PensionIncomeCreditMax);
        decimal fedPensionCredit = pensionCreditBase * fed.LowestRateForCredits;

        decimal fedDivCredit =
            (grossedUpEligible * fed.FedEligibleDtcRateOnGrossedUp) +
            (grossedUpNonElig * fed.FedNonEligibleDtcRateOnGrossedUp);

        decimal fedAfterCredits = Math.Max(0m,
            fedBase - fedBpaCredit - fedAgeCredit - fedPensionCredit - fedDivCredit);
        decimal federalTax = Round(fedAfterCredits);

        // ── (4) Provincial tax ──────────────────────────────────────────
        decimal provBase = ProgressiveTax(taxableIncome, prov.BaseRates);

        decimal provBpaCredit = prov.BasicPersonalAmount * prov.BasicCreditRate;

        decimal provAgeAmount = AgeAmount(inp.Age, netIncome,
                                    prov.AgeAmountBase, prov.AgeAmountReductionStart, prov.AgeAmountReductionRate);
        decimal provAgeCredit = provAgeAmount * prov.BasicCreditRate;
        // Line 86 — Provincial pension credit
        decimal provPensionCredit = Math.Min(eligiblePensionForCredit, prov.PensionIncomeCreditMax)
                                    * prov.BasicCreditRate;

        // Ontario: surtax is applied BEFORE dividend credits, on tax net of BPA/age/pension credits
        decimal provAfterBasicCredits = Math.Max(0m,
            provBase - provBpaCredit - provAgeCredit - provPensionCredit);

        decimal surtax1 = 0m, surtax2 = 0m;
        if (prov.HasSurtax)
        {
            if (prov.SurtaxThreshold1.HasValue && prov.SurtaxRate1.HasValue
                && provAfterBasicCredits > prov.SurtaxThreshold1.Value)
                surtax1 = (provAfterBasicCredits - prov.SurtaxThreshold1.Value) * prov.SurtaxRate1.Value;

            if (prov.SurtaxThreshold2.HasValue && prov.SurtaxRate2.HasValue
                && provAfterBasicCredits > prov.SurtaxThreshold2.Value)
                surtax2 = (provAfterBasicCredits - prov.SurtaxThreshold2.Value) * prov.SurtaxRate2.Value;
        }

        decimal provDivCredit =
            (grossedUpEligible * prov.EligibleDividendCreditRateOnGrossedUp) +
            (grossedUpNonElig * prov.NonEligibleDividendCreditRateOnGrossedUp);

        /* Ontario Provincial Health Premium (OHP) is a surtax applied on net income after credits, but before dividend credits.
         * It is calculated separately from the regular surtax, and added to the tax before subtracting the dividend credit.
         * This means it can trigger even if regular surtax doesn't, and it can increase total tax even if dividend credit fully offsets regular tax.
         * For simplicity, we calculate it here based on net income, rather than trying to back into the exact taxable income at which it would trigger.
         */

        decimal ontarioHealthPremium = 0m;
        if (inp.Province == "ON")
        {
            ontarioHealthPremium =
                ComputeOntarioHealthPremium(taxableIncome, tables.OntarioHealthPremium);
        }

        decimal provNet = Math.Max(0m,
            provAfterBasicCredits + surtax1 + surtax2
            + ontarioHealthPremium
            - provDivCredit);

        decimal provincialTax = Round(provNet);

        // ── (5) Payroll ──────────────────────────────────────────────────
        decimal cpp = 0m, ei = 0m;
        if (!inp.IsRetired && inp.EmploymentIncome > 0m)
        {
            cpp = Round(ComputeCpp(tables.Payroll, inp.EmploymentIncome));
            ei = Round(ComputeEi(tables.Payroll, inp.EmploymentIncome));
        }

        // ── (6) OAS clawback ─────────────────────────────────────────────
        decimal oasClawback = Round(ComputeOasClawback(tables.OAS, netIncome, inp.OasReceived));

        // ── (7) After-tax cash ───────────────────────────────────────────
        // Cash = actual amounts received (not grossed-up), minus deductions, minus RRSP (cash outflow)
        decimal actualCashReceived =
            inp.EmploymentIncome +
            inp.RrifWithdrawal +
            inp.DbPension +
            inp.CppBenefits +
            inp.OasReceived +
            inp.EligibleDividends +
            inp.NonEligibleDividends +
            inp.ActualCapitalGain +
            inp.InterestIncome +
            inp.ForeignIncome +
            inp.PensionSplitReceived -
            inp.PensionSplitTransferOut -
            inp.RrspContribution;

        decimal afterTaxCash = Round(
            actualCashReceived - federalTax - provincialTax - cpp - ei - oasClawback);

        // ── (8) Withdrawal Engine helper fields ──────────────────────────
        decimal fedMarginal = MarginalRate(taxableIncome, fed.BaseRates);
        decimal provMarginal = MarginalRate(taxableIncome, prov.BaseRates);

        decimal roomToNextFedBracket = RoomToNextBracket(taxableIncome, fed.BaseRates);

        decimal roomToClawback = netIncome >= tables.OAS.Threshold
            ? 0m
            : tables.OAS.Threshold - netIncome;

        decimal roomToSurtax = 0m;
        if (prov.HasSurtax && prov.SurtaxThreshold1.HasValue)
        {
            roomToSurtax = provAfterBasicCredits >= prov.SurtaxThreshold1.Value
                ? 0m
                : prov.SurtaxThreshold1.Value - provAfterBasicCredits;
        }

        return new TaxResult
        {
            TotalIncome = Round(totalIncome),
            NetIncome = Round(netIncome),
            TaxableIncome = Round(taxableIncome),

            FederalBaseTax = Round(fedBase),
            FederalBpaCredit = Round(fedBpaCredit),
            FederalAgeCredit = Round(fedAgeCredit),
            FederalPensionCredit = Round(fedPensionCredit),
            FederalDividendCredit = Round(fedDivCredit),
            FederalTax = federalTax,

            ProvincialBaseTax = Round(provBase),
            ProvincialBpaCredit = Round(provBpaCredit),
            ProvincialAgeCredit = Round(provAgeCredit),
            ProvincialPensionCredit = Round(provPensionCredit),
            ProvincialDividendCredit = Round(provDivCredit),
            ProvincialTaxBeforeSurtax = Round(provAfterBasicCredits),
            OntarioSurtaxTier1 = Round(surtax1),
            OntarioSurtaxTier2 = Round(surtax2),
            ProvincialTax = provincialTax,

            CPP = cpp,
            EI = ei,
            OasClawback = oasClawback,

            AfterTaxCash = afterTaxCash,

            FederalMarginalRate = fedMarginal,
            ProvincialMarginalRate = provMarginal,
            IncomeRoomToNextFederalBracket = Round(roomToNextFedBracket),
            IncomeRoomToOasClawback = Round(roomToClawback),
            IncomeRoomToOntarioSurtax = Round(roomToSurtax),
            OntarioHealthPremium = Round(ontarioHealthPremium),
        };
    }

    private static decimal ComputeOntarioHealthPremium(
        decimal taxableIncome,
        OntarioHealthPremiumPolicy ohp)
    {
        if (taxableIncome <= ohp.Thresholds[0])
            return 0m;

        decimal premium = 0m;

        // Tier 1: $20,001 – $36,000 → up to $300
        if (taxableIncome <= ohp.Thresholds[1])
            return (taxableIncome - ohp.Thresholds[0]) * 0.06m;

        premium = ohp.MaxPremiums[1];

        // Tier 2: $36,001 – $48,000 → up to $450
        if (taxableIncome <= ohp.Thresholds[2])
            return premium + (taxableIncome - ohp.Thresholds[1]) * 0.025m;

        premium = ohp.MaxPremiums[2];

        // Tier 3: $48,001 – $72,000 → up to $600
        if (taxableIncome <= ohp.Thresholds[3])
            return premium + (taxableIncome - ohp.Thresholds[2]) * 0.025m;

        premium = ohp.MaxPremiums[3];

        // Tier 4: $72,001 – $200,000 → up to $750
        if (taxableIncome <= ohp.Thresholds[4])
            return premium + (taxableIncome - ohp.Thresholds[3]) * 0.0025m;

        // Tier 5: over $200,000 → flat $900
        return ohp.MaxPremiums[5];
    }

    // =====================================================================
    //  Credit helpers
    // =====================================================================

    /// <summary>
    /// Pension income credit eligibility:
    ///   RRIF / LIF     → eligible if age ≥ 65
    ///   DB pension      → eligible at any age
    ///   Pension split received → always eligible
    ///   CPP / OAS      → NOT eligible
    /// </summary>
    private static decimal EligiblePensionIncome(TaxInput inp, int age)
    {
        decimal eligible = inp.DbPension + inp.PensionSplitReceived;
        if (age >= 65)
            eligible += inp.RrifWithdrawal;
        return eligible;
    }

    private static decimal AgeAmount(int age, decimal netIncome,
        decimal ageBase, decimal reductionStart, decimal reductionRate)
    {
        if (age < 65) return 0m;
        decimal reduction = Math.Max(0m, netIncome - reductionStart) * reductionRate;
        return Math.Max(0m, ageBase - reduction);
    }

    private static decimal ComputeFederalBpa(decimal netIncome, FederalPolicy fed)
    {
        // If no phaseout configured, return the flat max
        if (fed.BpaPhaseoutStart == 0m || fed.BpaPhaseoutEnd == 0m)
            return fed.BpaMax;
        if (netIncome <= fed.BpaPhaseoutStart) return fed.BpaMax;
        if (netIncome >= fed.BpaPhaseoutEnd) return fed.BpaMin;
        decimal t = (netIncome - fed.BpaPhaseoutStart)
                  / (fed.BpaPhaseoutEnd - fed.BpaPhaseoutStart);
        return fed.BpaMax - t * (fed.BpaMax - fed.BpaMin);
    }

    // =====================================================================
    //  Payroll helpers
    // =====================================================================

    private static decimal ComputeCpp(PayrollPolicy p, decimal employment)
    {
        decimal baseContrib = Math.Max(0m,
            Math.Min(employment, p.Ympe) - p.CppBasicExemption) * p.CppEmployeeRate;
        decimal cpp2Contrib = Math.Max(0m,
            Math.Min(employment, p.Yampe) - p.Ympe) * p.Cpp2EmployeeRate;
        return baseContrib + cpp2Contrib;
    }

    private static decimal ComputeEi(PayrollPolicy p, decimal employment)
        => Math.Min(employment, p.EiMie) * p.EiEmployeeRate;

    // =====================================================================
    //  OAS clawback
    // This is usually correct, but not strictly correct.
    // CRA OAS recovery uses:
    // Net income before adjustments, with certain add-backs
    // Common missing add-backs:
    // Capital loss carryforwards
    // Employment expense deductions
    // Some pension deductions
    // For a retirement-focused planner, this is probably acceptable — but it should be documented as an approximation.
    // =====================================================================
    private static decimal ComputeOasClawback(OasPolicy oas, decimal netIncome, decimal oasReceived)
    {
        if (netIncome <= oas.Threshold) return 0m;
        return Math.Min((netIncome - oas.Threshold) * oas.Rate, oasReceived);
    }

    // =====================================================================
    //  Progressive tax engine
    // =====================================================================

    public static decimal ProgressiveTax(decimal income, RateTable table)
    {
        if (table.Rates.Length != table.Brackets.Length + 1)
            throw new ArgumentException("Rates must be one more than Brackets.");

        if (income <= 0m) return 0m;

        decimal tax = 0m, previous = 0m;

        for (int i = 0; i < table.Brackets.Length; i++)
        {
            if (income <= table.Brackets[i])
            {
                tax += (income - previous) * table.Rates[i];
                return tax;
            }
            tax += (table.Brackets[i] - previous) * table.Rates[i];
            previous = table.Brackets[i];
        }
        tax += (income - previous) * table.Rates[^1];
        return tax;
    }

    /// <summary>Returns the marginal rate applicable to the next dollar of income.</summary>
    public static decimal MarginalRate(decimal income, RateTable table)
    {
        for (int i = 0; i < table.Brackets.Length; i++)
        {
            if (income < table.Brackets[i])
                return table.Rates[i];
        }
        return table.Rates[^1];
    }

    /// <summary>Returns remaining room in the current bracket (0 if at or above top bracket).</summary>
    public static decimal RoomToNextBracket(decimal income, RateTable table)
    {
        for (int i = 0; i < table.Brackets.Length; i++)
        {
            if (income < table.Brackets[i])
                return table.Brackets[i] - income;
        }
        return 0m;  // already in top bracket
    }

    // =====================================================================
    //  Utility
    // =====================================================================

    private static ProvincialPolicy GetProvincePolicy(string province, TaxTables tables)
    {
        var code = province.Trim().ToUpperInvariant();
        if (!tables.Provinces.TryGetValue(code, out var p))
            throw new NotSupportedException(
                $"Province '{code}' is not in the tax tables for {tables.TaxYear}.");
        return p;
    }

    private static decimal Round(decimal value)
        => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
