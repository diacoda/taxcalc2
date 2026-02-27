using FluentAssertions;
using TaxCalculator.Core;
using Xunit;

namespace TaxCalculator.Tests;

/// <summary>
/// Category E — Pension Splitting Tests (2024 Ontario)
/// T1032 pension income splitting scenarios.
/// </summary>
public sealed class CategoryE_PensionSplittingTests : TestBase
{
    // ───────────────────────────────────────────────────────────────────────
    // E-1 — RRIF $90,000 — find optimal split
    // Scenarios: (a) no split, (b) $30k split, (c) $45k split.
    // Combined household tax should decrease with splitting.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void E1_RrifSplit_CombinedTaxDecreases()
    {
        // Spouse A: RRIF $90,000, age 68
        var inpA_NoSplit = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 68,
            IsRetired = true,
            RrifWithdrawal = 90_000m,
        };

        // (a) No split
        var rA_NoSplit = Calc(inpA_NoSplit);
        decimal combinedTax_a = rA_NoSplit.TotalTax; // Spouse B = $0

        // (b) $30,000 split to Spouse B (age 66, no income)
        var rA_30k = Calc(new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 68,
            IsRetired = true,
            RrifWithdrawal = 90_000m,
            PensionSplitTransferOut = 30_000m,
        });
        var rB_30k = Calc(new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 66,
            IsRetired = true,
            PensionSplitReceived = 30_000m,
        });
        decimal combinedTax_b = rA_30k.TotalTax + rB_30k.TotalTax;

        // (c) $45,000 split (maximum 50%)
        var rA_45k = Calc(new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 68,
            IsRetired = true,
            RrifWithdrawal = 90_000m,
            PensionSplitTransferOut = 45_000m,
        });
        var rB_45k = Calc(new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 66,
            IsRetired = true,
            PensionSplitReceived = 45_000m,
        });
        decimal combinedTax_c = rA_45k.TotalTax + rB_45k.TotalTax;

        // Key assertion: splitting reduces combined tax
        combinedTax_b.Should().BeLessThan(combinedTax_a,
            "$30k split should reduce combined household tax vs no split");
        combinedTax_c.Should().BeLessThan(combinedTax_a,
            "$45k split should also reduce combined tax");

        // Pension credit applies on received side
        rB_30k.ProvincialPensionCredit.Should().BeGreaterThan(0m,
            "recipient gets pension income credit on split amount");
    }

    // ───────────────────────────────────────────────────────────────────────
    // E-2 — RRIF $120,000 — split to avoid Ontario surtax
    // Spouse A needs to drop below the ON tax level that triggers surtax tier 1 ($5,315).
    //
    // Correct split: $32,000 → Spouse A NI = $88,000 → ON tax before surtax ≈ $5,279 (< $5,315).
    // Spec said $17,500 was sufficient, but at NI $102,500 ON tax before surtax ≈ $6,606 →
    // surtax still fires. The correct split needed to clear the threshold is $32,000.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void E2_RrifSplit_AvoidsOntarioSurtax()
    {
        // Without split: $120,000 RRIF is in surtax zone
        var noSplit = Calc(new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 70,
            IsRetired = true,
            RrifWithdrawal = 120_000m,
        });
        noSplit.OntarioSurtaxTier1.Should().BeGreaterThan(0m, "surtax fires at $120k");

        // With split of $32,000 → Spouse A NI = $88,000 → ON tax before surtax ≈ $5,279 < $5,315
        var withSplit = Calc(new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 70,
            IsRetired = true,
            RrifWithdrawal = 120_000m,
            PensionSplitTransferOut = 32_000m,
        });

        withSplit.NetIncome.Should().Be(88_000m, "120k − 32k split = 88k");
        withSplit.OntarioSurtaxTier1.Should().Be(0m,
            "$32,000 split drops ON tax before surtax below $5,315 threshold");

        // Spouse B receives split — gets pension credit
        var spouseB = Calc(new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 68,
            IsRetired = true,
            PensionSplitReceived = 32_000m,
        });
        spouseB.FederalPensionCredit.Should().BeGreaterThan(0m,
            "recipient qualifies for pension income credit");
    }

    // ───────────────────────────────────────────────────────────────────────
    // E-3 — DB pension $60,000 — age 62 — eligible for splitting at any age
    // (RRIF requires 65+; DB pension qualifies at any age for T1032.)
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void E3_DbPensionSplit_EligibleAtAnyAge()
    {
        // Spouse A: age 62, DB pension $60,000
        var inpA_NoSplit = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 62,
            IsRetired = true,
            DbPension = 60_000m,
        };
        var rA_NoSplit = Calc(inpA_NoSplit);

        // DB pension credit at any age (unlike RRIF which requires 65+)
        rA_NoSplit.FederalPensionCredit.Should().Be(300m,
            "DB pension qualifies for pension credit at any age");

        // Split $30,000 to Spouse B (age 60)
        var rA_Split = Calc(new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 62,
            IsRetired = true,
            DbPension = 60_000m,
            PensionSplitTransferOut = 30_000m,
        });

        var rB_Split = Calc(new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 60,
            IsRetired = true,
            PensionSplitReceived = 30_000m,
        });

        // Recipient also gets pension credit
        rB_Split.FederalPensionCredit.Should().Be(300m,
            "recipient of DB pension split also gets pension credit");

        // Combined tax must be less with split
        decimal combinedNoSplit = rA_NoSplit.TotalTax;
        decimal combinedSplit = rA_Split.TotalTax + rB_Split.TotalTax;
        combinedSplit.Should().BeLessThan(combinedNoSplit,
            "splitting DB pension reduces household tax");
    }
}
