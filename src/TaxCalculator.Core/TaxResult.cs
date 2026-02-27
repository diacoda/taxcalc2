namespace TaxCalculator.Core;

/// <summary>
/// Full output from the tax calculator for one taxpayer for one year.
/// </summary>
public sealed class TaxResult
{
    // ── Income lines ────────────────────────────────────────────────
    public decimal TotalIncome { get; init; }   // before RRSP / split
    public decimal NetIncome { get; init; }   // CRA "net income" (Line 23600) — used for credits/clawback
    public decimal TaxableIncome { get; init; }   // after other deductions (currently same as NetIncome)

    // ── Federal tax ─────────────────────────────────────────────────
    public decimal FederalBaseTax { get; init; }   // progressive tax before credits
    public decimal FederalBpaCredit { get; init; }
    public decimal FederalAgeCredit { get; init; }
    public decimal FederalPensionCredit { get; init; }
    public decimal FederalDividendCredit { get; init; }
    public decimal FederalTax { get; init; }   // net federal (≥0)

    // ── Provincial tax ──────────────────────────────────────────────
    public decimal ProvincialBaseTax { get; init; }
    public decimal ProvincialBpaCredit { get; init; }
    public decimal ProvincialAgeCredit { get; init; }
    public decimal ProvincialPensionCredit { get; init; }
    public decimal ProvincialDividendCredit { get; init; }
    public decimal ProvincialTaxBeforeSurtax { get; init; }
    public decimal OntarioSurtaxTier1 { get; init; }
    public decimal OntarioSurtaxTier2 { get; init; }
    public decimal ProvincialTax { get; init; }   // net provincial (≥0)

    // ── Payroll / social ────────────────────────────────────────────
    public decimal CPP { get; init; }
    public decimal EI { get; init; }

    // ── OAS clawback ────────────────────────────────────────────────
    public decimal OasClawback { get; init; }

    // ── Aggregates ──────────────────────────────────────────────────
    public decimal TotalTax => FederalTax + ProvincialTax;
    public decimal TotalDeductions => FederalTax + ProvincialTax + CPP + EI + OasClawback;
    public decimal AfterTaxCash { get; init; }   // actual cash received minus all deductions

    // ── Withdrawal Engine helper fields ─────────────────────────────
    /// <summary>Marginal rate of the next dollar of ordinary income at federal level.</summary>
    public decimal FederalMarginalRate { get; init; }
    /// <summary>Marginal rate of the next dollar of ordinary income at provincial level.</summary>
    public decimal ProvincialMarginalRate { get; init; }
    /// <summary>How many more dollars of net income keep taxpayer in current federal bracket. 0 if already at top.</summary>
    public decimal IncomeRoomToNextFederalBracket { get; init; }
    /// <summary>How many more dollars of net income before OAS clawback begins. 0 if already in clawback zone.</summary>
    public decimal IncomeRoomToOasClawback { get; init; }
    /// <summary>How many more dollars of net income before Ontario surtax tier 1 fires. 0 if already in surtax.</summary>
    public decimal IncomeRoomToOntarioSurtax { get; init; }
    /// <summary>
    /// Ontario health premium amount, for use in withdrawal engine to determine if OHIP is more expensive than OAS clawback at low income levels.
    /// </summary>
    public decimal OntarioHealthPremium { get; init; }
}
