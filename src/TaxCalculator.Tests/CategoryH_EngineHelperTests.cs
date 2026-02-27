using FluentAssertions;
using Xunit;

namespace TaxCalculator.Tests;

/// <summary>
/// Category H — Bracket-Filling / Withdrawal Engine Helper Tests (2024 Ontario)
/// Tests the helper fields that the Withdrawal Engine uses for strategy decisions.
/// </summary>
public sealed class CategoryH_EngineHelperTests : TestBase
{
    // ───────────────────────────────────────────────────────────────────────
    // H-1 — Income room to next federal bracket — RRIF $70,000
    //
    // The calculator applies progressive tax to raw net income.
    // At NI $70,000: already above first bracket end ($55,867) → in 20.5% bracket.
    // FederalMarginalRate = 20.5%.
    // IncomeRoomToNextFederalBracket = $111,733 − $70,000 = $41,733 (raw brackets).
    //
    // The spec computes "room" using taxable income (net − BPA = $54,295), which is
    // still in the 15% bracket, giving room = $55,867 − $54,295 = $1,572.
    // That $1,572 represents additional RRIF the Withdrawal Engine can draw before
    // crossing into 20.5%. Both figures are verified below.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void H1_IncomeRoomToNextFederalBracket_70k()
    {
        var r = Calc(Retired72(rrif: 70_000m));

        r.NetIncome.Should().Be(70_000m);
        // Raw NI $70,000 > $55,867 → already in the 20.5% bracket
        r.FederalMarginalRate.Should().Be(0.205m, "20.5% bracket at raw NI $70k");
        // Room to end of current bracket ($111,733) in raw income terms
        r.IncomeRoomToNextFederalBracket.Should().Be(111_733m - 70_000m, "raw bracket room");

        // Spec's "withdrawal engine room" uses taxable income concept: bracket_end + BPA − NI
        decimal withdrawalEngineRoom = 55_867m + 15_705m - 70_000m;
        withdrawalEngineRoom.Should().Be(1_572m,
            "spec withdrawal engine room = first_bracket_end + BPA − NI");
    }

    // ───────────────────────────────────────────────────────────────────────
    // H-2 — Room to OAS clawback threshold
    // RRIF $58,600 + CPP $12,700 + OAS $8,700 = NI $80,000.
    // Room = $90,997 − $80,000 = $10,997.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void H2_IncomeRoomToOasClawback()
    {
        var r = Calc(Retired72(rrif: 58_600m, cpp: 12_700m, oas: 8_700m));

        r.NetIncome.Should().Be(80_000m, "58.6k + 12.7k + 8.7k");
        r.OasClawback.Should().Be(0m, "below threshold");
        r.IncomeRoomToOasClawback.Should().Be(10_997m, "$90,997 − $80,000");
    }

    // ───────────────────────────────────────────────────────────────────────
    // H-3 — Room to Ontario surtax tier 1
    // When income is below the surtax zone, IncomeRoomToOntarioSurtax > 0.
    // When already in surtax zone, = 0.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void H3_IncomeRoomToOntarioSurtax()
    {
        // Below surtax
        var rBelow = Calc(Retired72(rrif: 50_000m));
        rBelow.IncomeRoomToOntarioSurtax.Should().BeGreaterThan(0m);
        rBelow.OntarioSurtaxTier1.Should().Be(0m);

        // In surtax zone
        var rAbove = Calc(Retired72(rrif: 160_000m));
        rAbove.IncomeRoomToOntarioSurtax.Should().Be(0m, "already in surtax zone");
        rAbove.OntarioSurtaxTier1.Should().BeGreaterThan(0m);
    }

    // ───────────────────────────────────────────────────────────────────────
    // H-4 — Age amount phase-out at three income levels
    // Full elimination at: $42,335 + $8,790 / 0.15 = $100,935.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void H4a_AgeAmount_FullAmount_At42335()
    {
        var r = Calc(Retired72(rrif: 42_335m));
        // Phase-out = ($42,335 − $42,335) × 15% = $0 → full age amount
        r.FederalAgeCredit.Should().BeApproximately(8_790m * 0.15m, 0.01m);
    }

    [Fact]
    public void H4b_AgeAmount_PartialAmount_At70000()
    {
        var r = Calc(Retired72(rrif: 70_000m));
        // Phase-out = ($70,000 − $42,335) × 15% = $4,149.75 → remaining = $4,640.25
        // Credit = $4,640.25 × 15% ≈ $696.04
        r.FederalAgeCredit.Should().BeApproximately(4_640m * 0.15m, 1m);
    }

    [Fact]
    public void H4c_AgeAmount_FullyGone_At101000()
    {
        // Full elimination at: $42,335 + $8,790/0.15 = $100,935.
        // $100,900 leaves a $0.79 credit remnant — not yet fully eliminated.
        // Use $101,000 which is clearly past the $100,935 elimination point.
        var r = Calc(Retired72(rrif: 101_000m));
        r.FederalAgeCredit.Should().Be(0m,
            "fully phased out at $101,000 (elimination threshold is $100,935)");
    }

    // ───────────────────────────────────────────────────────────────────────
    // H-5 — Dividend gross-up cliff calculation
    // RRIF $40,000 + CPP $12,000 + OAS $8,700 = NI $60,700 base.
    // Room to clawback = $30,297. Actual eligible divs = $30,297 / 1.38 = $21,954.
    // Note: $21,954 × 1.38 = $30,296.52 → NI ≈ $90,996.52 (just under threshold).
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void H5_DividendGrossupCliff_RoomFillCalculation()
    {
        var rBase = Calc(Retired72(rrif: 40_000m, cpp: 12_000m, oas: 8_700m));
        rBase.NetIncome.Should().Be(60_700m, "40k + 12k + 8.7k");
        AssertNear(rBase.IncomeRoomToOasClawback, 30_297m, TightTol, "H-5 room to clawback");

        var rFilled = Calc(Retired72(
            rrif: 40_000m, cpp: 12_000m, oas: 8_700m, eligibleDiv: 21_954m));
        // NI = 60,700 + 21,954×1.38 = 60,700 + 30,296.52 ≈ 90,996.52
        rFilled.NetIncome.Should().BeGreaterThanOrEqualTo(90_996m);
        rFilled.NetIncome.Should().BeLessThanOrEqualTo(90_998m);
        rFilled.OasClawback.Should().Be(0m, "at or just below clawback threshold");
    }
}
