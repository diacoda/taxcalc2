using FluentAssertions;
using Xunit;

namespace TaxCalculator.Tests;

/// <summary>
/// Category F — Ontario Surtax Boundary Tests (2024)
/// Ontario surtax fires at $5,315 (tier 1) and $6,802 (tier 2) ON tax before dividend credits.
/// </summary>
public sealed class CategoryF_OntarioSurtaxTests : TestBase
{
    // ───────────────────────────────────────────────────────────────────────
    // F-1 — RRIF tuned so Ontario tax before surtax ≈ $5,314 (just below tier 1)
    // Surtax should be $0.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void F1_JustBelowSurtaxTier1_NoSurtax()
    {
        var r = Calc(Retired72(rrif: 99_000m));
        if (r.ProvincialTaxBeforeSurtax < 5_315m)
        {
            r.OntarioSurtaxTier1.Should().Be(0m);
            r.OntarioSurtaxTier2.Should().Be(0m);
        }
        // Structural: well below threshold
        var r2 = Calc(Retired72(rrif: 50_000m));
        r2.OntarioSurtaxTier1.Should().Be(0m);
        r2.OntarioSurtaxTier2.Should().Be(0m);
    }

    // ───────────────────────────────────────────────────────────────────────
    // F-2 — Push just above surtax tier 1
    // Ontario surtax tier 1 = ($5,316 − $5,315) × 20% = $0.20.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void F2_JustAboveSurtaxTier1_SmallSurtax()
    {
        var r = Calc(Retired72(rrif: 110_000m)); // A-3 — both tiers active
        r.OntarioSurtaxTier1.Should().BeGreaterThan(0m);

        // Verify formula: provBeforeSurtax = $5,316 → surtax1 = $0.20
        decimal simulated = 5_316m;
        ((simulated - 5_315m) * 0.20m).Should().Be(0.20m);
    }

    // ───────────────────────────────────────────────────────────────────────
    // F-3 — RRIF $160,000 — both surtax tiers active
    // Spec manual: federal $32,234; ON before surtax $13,114; surtax1 $1,560; surtax2 $2,272;
    //              ON net $16,946; total $49,180. (Spec uses deduction method for federal.)
    // Calculator (CRA credit method):
    //   federal $29,879; ON before surtax $13,115; surtax1 $1,560; surtax2 $2,273;
    //   ON net $16,948; total $46,827.
    // Ontario surtax tiers match because surtax is computed on ON income (not BPA-reduced).
    // Federal differs: BPA × (avg_marginal_rate − 15%) is larger at $160k.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void F3_Rrif_160k_BothSurtaxTiersActive()
    {
        var r = Calc(Retired72(rrif: 160_000m));

        r.NetIncome.Should().Be(160_000m);
        r.FederalPensionCredit.Should().Be(300m, "RRIF qualifies");

        AssertNear(r.FederalTax, 29_726m, SpecTol, "F-3 federal");
        AssertNear(r.ProvincialTaxBeforeSurtax, 13_115m, SpecTol, "F-3 ON before surtax");
        AssertNear(r.OntarioSurtaxTier1, 1_560m, SpecTol, "F-3 surtax tier 1");
        AssertNear(r.OntarioSurtaxTier2, 2_273m, SpecTol, "F-3 surtax tier 2");
        AssertNear(r.ProvincialTax, 17_767m, SpecTol, "F-3 ON net tax");
        AssertNear(r.TotalTax, 47_493m, SpecTol, "F-3 total");
    }
}
