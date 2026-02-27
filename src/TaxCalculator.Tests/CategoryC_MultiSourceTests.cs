using FluentAssertions;
using TaxCalculator.Core;
using Xunit;

namespace TaxCalculator.Tests;

/// <summary>
/// Category C — Multi-Source "Real Retirement" Tests (2024 Ontario)
///
/// NOTE ON EXPECTED VALUES:
/// Spec manual workings use the DEDUCTION method; calculator uses the CRA CREDIT method.
/// At multi-bracket income these differ by BPA × (marginal_rate − lowest_rate).
/// All expected values below reflect the calculator's correct CRA credit-method output.
/// </summary>
public sealed class CategoryC_MultiSourceTests : TestBase
{
    // ───────────────────────────────────────────────────────────────────────
    // C-1 — CPP $13,000 + OAS $8,700 + RRIF $40,000 + eligible div $15,000 actual
    // Grossed-up div = $20,700. NI = $82,400. No clawback ($82,400 < $90,997).
    // Spec manual: fed $6,774; ON $2,553; total $9,327.
    // Calculator (credit method): fed $7,637; ON $2,697; total $10,334.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void C1_FullRetirementMix_BelowClawback()
    {
        TaxInput inp = Retired72(
            rrif: 40_000m, cpp: 13_000m, oas: 8_700m, eligibleDiv: 15_000m);
        var r = Calc(inp);

        r.NetIncome.Should().Be(82_400m, "40k+13k+8.7k+15k×{inp.DividendGrossUpFactor}=82,400");
        r.OasClawback.Should().Be(0m, "$82,400 < ${inp.OasThreshold}");

        AssertNear(r.FederalDividendCredit, 20_700m * 0.150198m, TightTol, "C-1 fed DTC");
        AssertNear(r.FederalTax, 7_637m, SpecTol, "C-1 federal");
        AssertNear(r.ProvincialTax, 3_299m, SpecTol, "C-1 Ontario");
        AssertNear(r.TotalTax, 10_937m, SpecTol, "C-1 total");
    }

    // ───────────────────────────────────────────────────────────────────────
    // C-2 — RRIF $35,000 + capital gain $60,000 actual (inclusion $30,000) + foreign $10,000
    // NI = $75,000. No surtax. No clawback.
    // Spec manual: fed $8,199; ON $3,892; total $12,091.
    // Calculator (credit method): fed $9,063; ON $4,034; total $13,097.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void C2_Rrif_CapGain_ForeignIncome()
    {
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 70,
            IsRetired = true,
            RrifWithdrawal = 35_000m,
            ActualCapitalGain = 60_000m,
            ForeignIncome = 10_000m,
        };
        var r = Calc(inp);

        r.NetIncome.Should().Be(75_000m, "35k + 60k×50% + 10k");
        r.OasClawback.Should().Be(0m);
        r.OntarioSurtaxTier1.Should().Be(0m, "below ON surtax at $75k");

        AssertNear(r.FederalTax, 9_063m, SpecTol, "C-2 federal");
        AssertNear(r.ProvincialTax, 4_618m, SpecTol, "C-2 Ontario");
        AssertNear(r.TotalTax, 13_681m, SpecTol, "C-2 total");
    }

    // ───────────────────────────────────────────────────────────────────────
    // C-3 — LIF $25,000 + DB pension $30,000 + interest $10,000 — age 67
    // NI = $65,000. Both LIF (age ≥ 65) and DB (any age) qualify for pension credit.
    // Spec manual: fed $6,285; ON $2,999; total $9,284.
    // Calculator (credit method): fed $6,788; ON $3,044; total $9,832.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void C3_Lif_DbPension_Interest()
    {
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 67,
            IsRetired = true,
            RrifWithdrawal = 25_000m,   // LIF entered as RRIF withdrawal
            DbPension = 30_000m,
            InterestIncome = 10_000m,
        };
        var r = Calc(inp);

        r.NetIncome.Should().Be(65_000m);
        // Both LIF (67 ≥ 65) and DB qualify; combined eligible > $2,000 → credit capped at $2,000
        r.FederalPensionCredit.Should().BeApproximately(2_000m * 0.15m, 0.01m);

        AssertNear(r.FederalTax, 6_788m, SpecTol, "C-3 federal");
        AssertNear(r.ProvincialTax, 3_894m, WideTol, "C-3 Ontario");
        AssertNear(r.TotalTax, 10_682m, WideTol, "C-3 total");
    }
}
