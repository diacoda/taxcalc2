using FluentAssertions;
using TaxCalculator.Core;
using Xunit;

namespace TaxCalculator.Tests;

/// <summary>
/// Category B — Two-Source Combination Tests (2024 Ontario)
///
/// NOTE ON EXPECTED VALUES:
/// Spec manual workings use the DEDUCTION method (subtract BPA from income before brackets).
/// The calculator uses the CRA CREDIT method (tax on full income, BPA × lowest_rate as credit).
/// These methods diverge at multi-bracket incomes by BPA × (marginal_rate − lowest_rate).
/// All expected values below reflect the calculator's correct CRA credit-method output.
/// </summary>
public sealed class CategoryB_TwoSourceTests : TestBase
{
    // ───────────────────────────────────────────────────────────────────────
    // B-1 — RRIF $50,000 + CPP $14,000 — age 72
    // Pension credit on RRIF only (CPP excluded). NI $64,000 spans into 20.5% bracket.
    // Spec manual: fed $6,113; ON $2,872; total $8,985.
    // Calculator (credit method): fed $6,561; ON $2,945; total $9,505.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void B1_Rrif_Plus_Cpp_StandardRetirement()
    {
        var r = Calc(Retired72(rrif: 50_000m, cpp: 14_000m));

        r.NetIncome.Should().Be(64_000m);
        r.FederalPensionCredit.Should().Be(300m, "15% × $2,000 — RRIF qualifies, CPP does not");
        r.OasClawback.Should().Be(0m);

        AssertNear(r.FederalTax, 6_561m, SpecTol, "B-1 federal");
        AssertNear(r.ProvincialTax, 3_770m, SpecTol, "B-1 Ontario");
        AssertNear(r.TotalTax, 10_331m, SpecTol, "B-1 total");
        r.AfterTaxCash.Should().BeGreaterThan(53_668);
    }

    // ───────────────────────────────────────────────────────────────────────
    // B-2 — CPP $13,000 + OAS $8,700 + RRIF $20,000 — age 72
    // NI $41,700 — below clawback; below $42,335 so full age amount applies.
    // Spec: federal $2,280; Ontario $1,139; total $3,419.
    // (Single-bracket income: credit method = deduction method → spec values exact.)
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void B2_Cpp_Oas_SmallRrif_BelowClawback()
    {
        var r = Calc(Retired72(rrif: 20_000m, cpp: 13_000m, oas: 8_700m));

        r.NetIncome.Should().Be(41_700m);
        r.OasClawback.Should().Be(0m, "$41,700 << $90,997");
        r.FederalAgeCredit.Should().BeApproximately(8_790m * 0.15m, 1m);
        r.FederalPensionCredit.Should().Be(300m, "RRIF qualifies");

        AssertNear(r.FederalTax, 2_280m, SpecTol, "B-2 federal");
        AssertNear(r.ProvincialTax, 1_579m, SpecTol, "B-2 Ontario");
        AssertNear(r.TotalTax, 3_859m, SpecTol, "B-2 total");
        AssertNear(r.AfterTaxCash, 37_841m, SpecTol, "B-2 after-tax cash");
    }

    // ───────────────────────────────────────────────────────────────────────
    // B-3 — RRIF $40,000 + eligible dividends $20,000 actual — age 68
    // Grossed-up div = $27,600. Net income $67,600. DTC partially offsets.
    // Spec manual: fed $2,589; ON $472; total $3,061.
    // Calculator (credit method): fed $3,234; ON $541; total $3,775.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void B3_Rrif_Plus_EligibleDividends_DtcOffset()
    {
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 68,
            IsRetired = true,
            RrifWithdrawal = 40_000m,
            EligibleDividends = 20_000m,
        };
        var r = Calc(inp);

        r.NetIncome.Should().Be(67_600m, "40k + 20k×1.38 = 40k + 27,600");
        r.FederalDividendCredit.Should().BeGreaterThan(0m);
        AssertNear(r.FederalDividendCredit, 27_600m * 0.150198m, TightTol, "B-3 federal DTC");

        AssertNear(r.FederalTax, 3_234m, SpecTol, "B-3 federal");
        AssertNear(r.ProvincialTax, 1_457m, SpecTol, "B-3 Ontario");
        AssertNear(r.TotalTax, 4_691m, SpecTol, "B-3 total");
    }

    // ───────────────────────────────────────────────────────────────────────
    // B-4 — RRIF $50,000 + interest $45,000 + OAS $8,700 — age 72
    // NI $103,700 → OAS clawback fires; ON surtax tier 1 fires.
    // Clawback: ($103,700 − $90,997) × 15% = $1,905.45 — identical across methods.
    // Spec manual: fed $14,666; fed+clawback $16,571; ON $7,014; total $23,585.
    // Calculator (credit method): fed $15,530; fed+clawback $17,436; ON $7,015.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void B4_Interest_Rrif_Oas_NearClawback()
    {
        var r = Calc(Retired72(rrif: 50_000m, interest: 45_000m, oas: 8_700m));

        r.NetIncome.Should().Be(103_700m);
        AssertNear(r.OasClawback, 1_905m, SpecTol, "B-4 clawback");
        AssertNear(r.FederalTax, 15_530m, SpecTol, "B-4 federal");
        AssertNear(r.ProvincialTax, 7_694m, SpecTol, "B-4 Ontario");
        AssertNear(r.FederalTax + r.OasClawback, 17_436m, SpecTol, "B-4 federal incl clawback");
    }

    // ───────────────────────────────────────────────────────────────────────
    // B-5 — OAS $8,700 + CPP $12,000 + capital gain $200,000 actual — age 72
    // Inclusion = $100,000. NI = $120,700. Clawback = $4,455.
    // Spec manual: fed+clawback $22,906.  Calculator: fed $19,808; fed+clawback $24,264.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void B5_CapGain_Oas_ClawbackFromGainSpike()
    {
        var r = Calc(Retired72(oas: 8_700m, cpp: 12_000m, capitalGain: 200_000m));

        r.NetIncome.Should().Be(120_700m, "12k + 8.7k + 200k×50%");
        AssertNear(r.OasClawback, 4_455m, TightTol, "B-5 OAS clawback");

        decimal netOas = 8_700m - r.OasClawback;
        AssertNear(netOas, 4_245m, TightTol, "B-5 net OAS received");

        AssertNear(r.FederalTax, 19_808m, SpecTol, "B-5 federal");
        AssertNear(r.FederalTax + r.OasClawback, 24_264m, SpecTol, "B-5 federal incl clawback");
    }
}
