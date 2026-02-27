namespace TaxCalculator.Core;

/// <summary>
/// All income and deduction inputs for one taxpayer for one tax year.
/// Amounts are actual cash amounts (before any gross-up or inclusion adjustments).
/// </summary>
public sealed class TaxInput
{
    // ── Identification ──────────────────────────────────────────────
    public int    TaxYear  { get; init; }
    public string Province { get; init; } = "ON";
    public int    Age      { get; init; }

    // ── Employment ──────────────────────────────────────────────────
    /// <summary>T4 box 14. Triggers CPP/EI unless IsRetired.</summary>
    public decimal EmploymentIncome { get; init; }
    public bool    IsRetired        { get; init; }   // suppresses CPP/EI

    // ── Registered withdrawals ──────────────────────────────────────
    /// <summary>T4RIF — fully taxable; pension-credit-eligible if age 65+.</summary>
    public decimal RrifWithdrawal { get; init; }

    /// <summary>T4A box 16 — DB pension; pension-credit-eligible at any age.</summary>
    public decimal DbPension { get; init; }

    // ── Government benefits ─────────────────────────────────────────
    /// <summary>T4A(P) — fully taxable; NOT pension-credit-eligible.</summary>
    public decimal CppBenefits { get; init; }

    /// <summary>T4A(OAS) — fully taxable; triggers clawback above threshold; NOT pension-credit-eligible.</summary>
    public decimal OasReceived { get; init; }

    // ── Investment income ───────────────────────────────────────────
    /// <summary>T5 box 25 — actual (pre-gross-up) amount. DTC applies.</summary>
    public decimal EligibleDividends    { get; init; }

    /// <summary>T5 box 10 — actual (pre-gross-up) amount. Lower DTC.</summary>
    public decimal NonEligibleDividends { get; init; }

    /// <summary>Taxable capital gain = ActualGain × 50% inclusion rate.</summary>
    public decimal ActualCapitalGain { get; init; }

    /// <summary>T5 box 13 / T3 — fully taxable, no DTC.</summary>
    public decimal InterestIncome { get; init; }

    /// <summary>T3/T5 foreign box — fully taxable as ordinary income (no gross-up).</summary>
    public decimal ForeignIncome { get; init; }

    // ── Deductions ──────────────────────────────────────────────────
    public decimal RrspContribution { get; init; }

    // ── Pension splitting (T1032) ───────────────────────────────────
    /// <summary>Amount transferred OUT to spouse (reduces this person's taxable income; must come from eligible pension source).</summary>
    public decimal PensionSplitTransferOut { get; init; }

    /// <summary>Amount received IN from spouse (adds to this person's taxable income; always pension-credit-eligible).</summary>
    public decimal PensionSplitReceived { get; init; }
}
