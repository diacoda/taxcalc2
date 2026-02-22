using TaxCalculator.Tables;
using TaxCalculator.Core.Providers;

namespace TaxCalculator.Core;

/// <summary>
/// Canadian personal tax calculator (2025 tables externalized).
/// - Uses decimal for money & rounds final outputs to cents (AwayFromZero).
/// - Supports ON and BC with a table provider (default: 2025).
/// </summary>
public class CalculatorContext
{
    public int TaxableYear { get; }
    private readonly TaxTables _tables;

    // -------------------- INPUT PROPERTIES --------------------
    public bool IsRetired { get; }
    public decimal EmploymentIncome { get; }
    public decimal RRSPContribution { get; }
    public decimal EligibleDividends { get; }
    public decimal NonEligibleDividends { get; }
    public decimal CapitalGains { get; }
    public decimal RRIFWithdrawals { get; }
    public decimal PensionIncome { get; }
    public decimal OASReceived { get; }
    public string Province { get; }
    public int Age { get; }

    // -------------------- INTERMEDIATE --------------------
    public decimal TotalIncomeForTax { get; private set; }
    public decimal NetIncomeForTax { get; private set; }
    public decimal TaxableIncome { get; private set; }
    public decimal OASClawback { get; private set; }

    // -------------------- OUTPUTS --------------------
    public decimal FederalTax { get; private set; }
    public decimal ProvincialTax { get; private set; }
    public decimal CPP { get; private set; }
    public decimal EI { get; private set; }
    public decimal NetIncome { get; private set; }

    // -------------------- CTOR --------------------
    public CalculatorContext(
        int taxableYear,
        int age,
        bool isRetired,
        decimal employmentIncome,
        decimal rrspContribution,
        decimal eligibleDividends,
        decimal nonEligibleDividends,
        decimal capitalGains,
        decimal rrifWithdrawals,
        decimal pensionIncome,
        decimal oasReceived,
        string province,
        decimal? fixedInflationRate = null,
        Dictionary<int, decimal>? historicalCpi = null)
    {
        TaxableYear = taxableYear;
        Age = age;
        IsRetired = isRetired;
        EmploymentIncome = employmentIncome;
        RRSPContribution = rrspContribution;
        EligibleDividends = eligibleDividends;
        NonEligibleDividends = nonEligibleDividends;
        CapitalGains = capitalGains;
        RRIFWithdrawals = rrifWithdrawals;
        PensionIncome = pensionIncome;
        OASReceived = oasReceived;
        Province = province?.Trim().ToUpperInvariant() ?? "ON";

        _tables = GetTables(taxableYear);

        if (fixedInflationRate.HasValue)
        {
            _tables = TaxTableInflationAdjuster.ApplyFixedRate(_tables, fixedInflationRate.Value);
        }
        else if (historicalCpi != null && historicalCpi.TryGetValue(DateTime.Now.Year, out var cpi))
        {
            _tables = TaxTableInflationAdjuster.ApplyCpi(_tables, cpi);
        }
    }

    // -------------------- MAIN --------------------
    public void Calculate()
    {
        var fed = _tables.Federal;

        // (1) Build line-like amounts
        decimal grossedUpEligible = EligibleDividends * fed.EligibleDividendGrossUp;
        decimal grossedUpNonElig = NonEligibleDividends * fed.NonEligibleDividendGrossUp;
        decimal taxableCapitalGains = CapitalGains * fed.CapitalGainsInclusion;

        TotalIncomeForTax = EmploymentIncome + RRIFWithdrawals + PensionIncome + OASReceived
            + grossedUpEligible + grossedUpNonElig + taxableCapitalGains;

        NetIncomeForTax = Math.Max(0m, TotalIncomeForTax - RRSPContribution);
        TaxableIncome = NetIncomeForTax;

        // (2) Federal base
        decimal federalBase = ComputeProgressiveTax(TaxableIncome, fed.BaseRates.Brackets, fed.BaseRates.Rates);

        // (3) Federal credits
        decimal fedBpaAmount = ComputeFederalBpa(NetIncomeForTax);
        decimal fedBpaCredit = fedBpaAmount * fed.LowestRateForCredits;

        decimal fedAgeCredit = CalculateFederalAgeAmountCredit(Age, NetIncomeForTax, fed);

        decimal fedDivCredit = (EligibleDividends * fed.EligibleDividendGrossUp * fed.FedEligibleDtcRateOnGrossedUp)
                             + (NonEligibleDividends * fed.NonEligibleDividendGrossUp * fed.FedNonEligibleDtcRateOnGrossedUp);

        decimal fedAfterCredits = Math.Max(0m, federalBase - fedBpaCredit - fedAgeCredit - fedDivCredit);
        FederalTax = RoundMoney(fedAfterCredits);

        // (4) Provincial (ON/BC)
        var prov = GetProvincePolicy();
        decimal provBase = ComputeProgressiveTax(TaxableIncome, prov.BaseRates.Brackets, prov.BaseRates.Rates);

        // Provincial BPA
        decimal provAfterBpa = Math.Max(0m, provBase - (prov.BasicPersonalAmount * prov.BasicCreditRate));

        // Ontario surtax (if applicable) – applied before dividend credits
        decimal provBeforeDiv = provAfterBpa;
        if (prov.HasSurtax)
        {
            decimal surtax = 0m;
            if (prov.SurtaxThreshold1.HasValue && prov.SurtaxRate1.HasValue && provAfterBpa > prov.SurtaxThreshold1.Value)
                surtax += prov.SurtaxRate1.Value * (provAfterBpa - prov.SurtaxThreshold1.Value);

            if (prov.SurtaxThreshold2.HasValue && prov.SurtaxRate2.HasValue && provAfterBpa > prov.SurtaxThreshold2.Value)
                surtax += prov.SurtaxRate2.Value * (provAfterBpa - prov.SurtaxThreshold2.Value);

            provBeforeDiv += surtax;
        }

        // Provincial dividend credits (on grossed-up amounts)
        decimal provDivCredit =
            (EligibleDividends * fed.EligibleDividendGrossUp * prov.EligibleDividendCreditRateOnGrossedUp) +
            (NonEligibleDividends * fed.NonEligibleDividendGrossUp * prov.NonEligibleDividendCreditRateOnGrossedUp);

        ProvincialTax = RoundMoney(Math.Max(0m, provBeforeDiv - provDivCredit));

        // (5) CPP/EI
        if (IsRetired)
        {
            CPP = 0m;
            EI = 0m;
        }
        else
        {
            CPP = RoundMoney(CalculateCpp(_tables.Payroll, EmploymentIncome));
            EI = RoundMoney(CalculateEi(_tables.Payroll, EmploymentIncome));
        }

        // (6) OAS clawback
        OASClawback = RoundMoney(CalculateOasClawback(_tables.OAS, NetIncomeForTax, OASReceived));

        // (7) Net cash
        /*decimal cashTotalIncome = EmploymentIncome + RRIFWithdrawals + PensionIncome
                                + OASReceived + EligibleDividends + NonEligibleDividends + CapitalGains;*/
        decimal cashTotalIncome = EmploymentIncome + RRIFWithdrawals + PensionIncome
                        + OASReceived + EligibleDividends + NonEligibleDividends + CapitalGains
                        - RRSPContribution;
        NetIncome = RoundMoney(cashTotalIncome - (FederalTax + ProvincialTax + CPP + EI + OASClawback));
    }

    // Tax table 
    private TaxTables GetTables(int taxableYear)
    {
        var tablesPath = Path.Combine(AppContext.BaseDirectory, "Config", $"tax_table_{taxableYear}.json");
        ITaxTablesProvider provider = new JsonTaxTablesProvider(tablesPath);
        return (provider ?? TaxTables2025Provider.Default).Get();
    }
    // -------------------- Helpers (Federal) --------------------
    private decimal ComputeFederalBpa(decimal netIncomeForTax)
    {
        var f = _tables.Federal;
        //"bpaPhaseoutStart": 0, /*177882,*/
        //"bpaPhaseoutEnd": 0, /*253414,*/

        /*
        if (netIncomeForTax <= f.BpaPhaseoutStart) return f.BpaMax;
        if (netIncomeForTax >= f.BpaPhaseoutEnd) return f.BpaMin;
        decimal t = (netIncomeForTax - f.BpaPhaseoutStart) / (f.BpaPhaseoutEnd - f.BpaPhaseoutStart);
        return f.BpaMax - t * (f.BpaMax - f.BpaMin);*/

        // If no phaseout values are provided, just return max
        if (f.BpaPhaseoutStart == 0 || f.BpaPhaseoutEnd == 0)
            return f.BpaMax;

        if (netIncomeForTax <= f.BpaPhaseoutStart) return f.BpaMax;
        if (netIncomeForTax >= f.BpaPhaseoutEnd) return f.BpaMin;

        decimal t = (netIncomeForTax - f.BpaPhaseoutStart)
                / (f.BpaPhaseoutEnd - f.BpaPhaseoutStart);
        return f.BpaMax - t * (f.BpaMax - f.BpaMin);
    }

    private decimal CalculateFederalAgeAmountCredit(int age, decimal netIncomeForTax, FederalPolicy f)
    {
        if (age < 65) return 0m;
        decimal reduction = Math.Max(0m, netIncomeForTax - f.AgeAmountReductionStart) * f.AgeAmountReductionRate;
        decimal eligible = Math.Max(0m, f.AgeAmountBase - reduction);
        return eligible * f.LowestRateForCredits;
    }

    // -------------------- Helpers (Provincial) --------------------
    private ProvincialPolicy GetProvincePolicy()
    {
        if (!_tables.Provinces.TryGetValue(Province, out var p))
            throw new NotSupportedException($"Province '{Province}' is not supported by the current tables.");
        return p;
    }

    // -------------------- Helpers (Payroll/OAS) --------------------
    private decimal CalculateCpp(PayrollPolicy payroll, decimal pensionable)
    {
        decimal baseContrib = Math.Max(0m, Math.Min(pensionable, payroll.Ympe) - payroll.CppBasicExemption) * payroll.CppEmployeeRate;
        decimal cpp2Contrib = Math.Max(0m, Math.Min(pensionable, payroll.Yampe) - payroll.Ympe) * payroll.Cpp2EmployeeRate;
        return baseContrib + cpp2Contrib;
    }

    private decimal CalculateEi(PayrollPolicy payroll, decimal insurable)
        => Math.Min(insurable, payroll.EiMie) * payroll.EiEmployeeRate;

    private decimal CalculateOasClawback(OasPolicy oas, decimal netIncomeForTax, decimal oasReceived)
    {
        if (netIncomeForTax <= oas.Threshold) return 0m;
        return Math.Min((netIncomeForTax - oas.Threshold) * oas.Rate, oasReceived);
    }

    // -------------------- Shared helpers --------------------
    private decimal ComputeProgressiveTax(decimal income, decimal[] brackets, decimal[] rates)
    {
        if (rates == null || brackets == null || rates.Length != brackets.Length + 1)
            throw new ArgumentException("Rates must be one more than brackets.");

        decimal tax = 0m, previous = 0m, remaining = income;

        for (int i = 0; i < brackets.Length; i++)
        {
            if (income <= brackets[i])
            {
                tax += remaining * rates[i];
                return tax;
            }
            decimal width = brackets[i] - previous;
            tax += width * rates[i];
            remaining -= width;
            previous = brackets[i];
        }
        tax += remaining * rates[^1];
        return tax;
    }

    private decimal RoundMoney(decimal value)
        => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
