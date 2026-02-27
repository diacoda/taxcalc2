using FluentAssertions;
using TaxCalculator.Core;
using Xunit;

namespace TaxCalculator.Tests;

/// <summary>
/// Category D — OAS Clawback Edge Cases (2024 Ontario)
/// Critical boundary tests. The Withdrawal Engine depends on precise clawback prediction.
/// </summary>
public sealed class CategoryD_OasClawbackTests : TestBase
{
    // ───────────────────────────────────────────────────────────────────────
    // D-1 — Net income $90,996 — exactly $1 below threshold
    // OAS clawback must be $0.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void D1_NetIncome_OneBelowThreshold_ZeroClawback()
    {
        // RRIF $70,000 + CPP $12,296 + OAS $8,700 → NI = $90,996
        var r = Calc(Retired72(rrif: 70_000m, cpp: 12_296m, oas: 8_700m));

        r.NetIncome.Should().Be(90_996m);
        r.OasClawback.Should().Be(0m, "NI $1 below $90,997 threshold");
    }

    // ───────────────────────────────────────────────────────────────────────
    // D-2 — Net income $90,998 — exactly $1 above threshold
    // Clawback = $1 × 15% = $0.15.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void D2_NetIncome_OneAboveThreshold_Fifteen_Cents_Clawback()
    {
        // RRIF $70,002 + CPP $12,296 + OAS $8,700 → NI = $90,998
        var r = Calc(Retired72(rrif: 70_002m, cpp: 12_296m, oas: 8_700m));

        r.NetIncome.Should().Be(90_998m);
        r.OasClawback.Should().Be(0.15m, "$1 × 15% = $0.15");
    }

    // ───────────────────────────────────────────────────────────────────────
    // D-3 — Full OAS elimination
    // Full elimination at net income ≥ $90,997 + ($8,700 / 0.15) = $148,997.
    // Note: spec incorrectly states $148,451; actual formula requires $148,997.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void D3_OasFullElimination_ClawbackCappedAtGrossOas()
    {
        // RRIF $125,751 + CPP $14,000 + OAS $8,700 = $148,451 — but this doesn't fully eliminate
        // Use $149,200 to guarantee full elimination (148,997 needed)
        var r = Calc(Retired72(rrif: 126_500m, cpp: 14_000m, oas: 8_700m));

        r.NetIncome.Should().BeGreaterThanOrEqualTo(148_997m);
        r.OasClawback.Should().Be(8_700m, "clawback capped at gross OAS received");
    }

    // Also verify spec's exact inputs just short of full elimination
    [Fact]
    public void D3b_SpecInputs_148451_PartialClawback()
    {
        var r = Calc(Retired72(rrif: 125_751m, cpp: 14_000m, oas: 8_700m));

        // NI = $148,451. Clawback = (148,451 − 90,997) × 15% = $8,618 (not capped)
        r.NetIncome.Should().Be(148_451m);
        AssertNear(r.OasClawback, 8_618m, TightTol, "D-3b partial clawback at spec income");
        r.OasClawback.Should().BeLessThan(8_700m, "not yet fully eliminated at $148,451");
    }

    // ───────────────────────────────────────────────────────────────────────
    // D-4 — Dividend gross-up triggers clawback
    // OAS $8,700 + CPP $12,000 + eligible div $52,000 actual.
    // Grossed-up: $52,000 × 1.38 = $71,760. NI = $92,460. Clawback = $219.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void D4_DividendGrossup_PushesIntoClawbackZone()
    {
        var r = Calc(Retired72(oas: 8_700m, cpp: 12_000m, eligibleDiv: 52_000m));

        r.NetIncome.Should().Be(92_460m, "8.7k + 12k + 52k×1.38 = 92,460");
        AssertNear(r.OasClawback, 219m, TightTol, "D-4 clawback = (92,460−90,997)×15%");
    }

    // ───────────────────────────────────────────────────────────────────────
    // D-5 — Pension split drops Spouse A below clawback threshold
    // A: RRIF $75,000 + CPP $13,000 + OAS $8,700 → NI before split = $96,700.
    // Split $5,703 to B → A NI = $90,997 exactly → OAS clawback = $0.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void D5_PensionSplit_EliminatesClawback()
    {
        // Without split
        var noSplit = Calc(Retired72(rrif: 75_000m, cpp: 13_000m, oas: 8_700m));
        noSplit.NetIncome.Should().Be(96_700m);
        AssertNear(noSplit.OasClawback, 855m, TightTol, "D-5 clawback without split");

        // With split of $5,703 to spouse B
        var withSplit = Calc(Retired72(
            rrif: 75_000m, cpp: 13_000m, oas: 8_700m, splitOut: 5_703m));
        withSplit.NetIncome.Should().Be(90_997m, "96,700 − 5,703 = 90,997");
        withSplit.OasClawback.Should().Be(0m, "exactly at threshold → no clawback");

        // Spouse B (recipient)
        var spouseB = Calc(new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 70,
            IsRetired = true,
            PensionSplitReceived = 5_703m,
        });
        spouseB.NetIncome.Should().Be(5_703m);
        spouseB.TotalTax.Should().Be(0m, "spouse B income below BPA");
    }
}
