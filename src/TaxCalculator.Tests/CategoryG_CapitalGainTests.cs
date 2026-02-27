using FluentAssertions;
using Xunit;

namespace TaxCalculator.Tests;

/// <summary>
/// Category G — Capital Gains Interaction Tests (2024 Ontario)
/// Tests periodic rebalancing gains and gains that push into OAS clawback zone.
/// </summary>
public sealed class CategoryG_CapitalGainTests : TestBase
{
    // ───────────────────────────────────────────────────────────────────────
    // G-1 — RRIF $45,000 + CPP $12,000 + OAS $8,700 + small gain $10,000 actual
    // Taxable inclusion = $5,000. Net income = $70,700. No clawback, no surtax.
    // Marginal rate on gain inclusion: 20.5% (fed) + 9.15% (ON) = 29.65%.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void G1_SmallPeriodicGain_NormalTaxation()
    {
        var r = Calc(Retired72(
            rrif: 45_000m, cpp: 12_000m, oas: 8_700m, capitalGain: 10_000m));

        r.NetIncome.Should().Be(70_700m, "45k + 12k + 8.7k + 10k×50%");
        r.OasClawback.Should().Be(0m, "$70,700 < $90,997");
        r.OntarioSurtaxTier1.Should().Be(0m, "$70,700 below surtax zone");

        r.FederalMarginalRate.Should().Be(0.205m, "income in 20.5% bracket at $70,700");
        r.ProvincialMarginalRate.Should().Be(0.0915m, "income in 9.15% ON bracket");
    }

    // ───────────────────────────────────────────────────────────────────────
    // G-2 — Gain pushes from below clawback into clawback zone
    // RRIF $67,000 + CPP $12,000 + OAS $9,000 baseline NI = $88,000 (no clawback).
    // Add capital gain $20,000 actual → inclusion $10,000 → NI = $98,000.
    // OAS clawback = ($98,000 − $90,997) × 15% = $1,050.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void G2_CapGain_SpikePushesIntoClawback()
    {
        // Baseline (no gain)
        var baseline = Calc(Retired72(rrif: 67_000m, cpp: 12_000m, oas: 9_000m));
        baseline.NetIncome.Should().Be(88_000m);
        baseline.OasClawback.Should().Be(0m, "baseline $88k is below clawback");

        // With gain
        var r = Calc(Retired72(rrif: 67_000m, cpp: 12_000m, oas: 9_000m, capitalGain: 20_000m));
        r.NetIncome.Should().Be(98_000m, "88k + 10k inclusion");
        AssertNear(r.OasClawback, 1_050m, TightTol, "G-2 OAS clawback from gain spike");

        // Net OAS received
        decimal netOas = 9_000m - r.OasClawback;
        AssertNear(netOas, 7_950m, TightTol, "G-2 net OAS");
    }
}
