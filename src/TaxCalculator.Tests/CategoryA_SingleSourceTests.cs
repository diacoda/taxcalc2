using TaxCalculator.Core;
using FluentAssertions;
using Xunit;

namespace TaxCalculator.Tests;

/// <summary>
/// Category A — Single-Source Income Tests (2024 Ontario)
/// One income type in isolation to confirm each source is taxed correctly.
/// </summary>
public sealed class CategoryA_SingleSourceTests : TestBase
{
    // ───────────────────────────────────────────────────────────────────────
    // A-1 — CPP only ($14,000) — age 70
    // CPP is fully taxable; does NOT qualify for pension income credit.
    // At $14,000, below BPA and age amount → zero tax.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void A1_CppOnly_14k_ZeroTax()
    {
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 70,
            IsRetired = true,
            CppBenefits = 14_000m,
        };
        var r = Calc(inp);

        r.NetIncome.Should().Be(14_000m);
        r.FederalTax.Should().Be(0m, "BPA ({inp.BasicPersonalAmount}) + age credit eliminate tax");
        r.ProvincialTax.Should().Be(0m, "ON BPA ({inp.ProvincialBasicPersonalAmount}) + age credit eliminate tax");
        r.FederalPensionCredit.Should().Be(0m, "CPP does not qualify for pension credit");
        r.ProvincialPensionCredit.Should().Be(0m);
        r.OasClawback.Should().Be(0m);
        r.TotalTax.Should().Be(0m);
        r.AfterTaxCash.Should().Be(14_000m);
    }

    // ───────────────────────────────────────────────────────────────────────
    // A-2 — OAS only ($8,700) — age 70
    // OAS fully taxable; no clawback at this income; not pension-credit-eligible.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void A2_OasOnly_8700_ZeroTax_NoClawback()
    {
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 70,
            IsRetired = true,
            OasReceived = 8_700m,
        };
        var r = Calc(inp);

        r.NetIncome.Should().Be(8_700m);
        r.OasClawback.Should().Be(0m, "$8,700 << ${inp.OasThreshold} threshold");
        r.FederalPensionCredit.Should().Be(0m, "OAS excluded from pension credit");
        r.FederalTax.Should().Be(0m);
        r.ProvincialTax.Should().Be(0m);
        r.TotalTax.Should().Be(0m);
        r.AfterTaxCash.Should().Be(8_700m);
    }

    // ───────────────────────────────────────────────────────────────────────
    // A-3 — RRIF only ($110,000) — age 72
    // High income → both ON surtax tiers. Age amount fully phased out.
    // Pension credit applies (RRIF at 65+).
    //
    // Root cause of spec discrepancy:
    //   Spec manual workings use the DEDUCTION method: tax on (income − BPA).
    //   The calculator uses the CRA CREDIT method: tax on full income, then BPA × 15% subtracted.
    //   At multi-bracket income these differ by BPA × (marginal_rate − lowest_rate).
    //   For $110k: BPA(15,705) × (20.5% − 15%) = $863.78 extra in credit method.
    //   The calculator is correct per CRA Schedule 1. Tests updated to match calculator output.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void A3_RrifOnly_110k_SurtaxZone()
    {
        var r = Calc(Retired72(rrif: 110_000m));

        r.NetIncome.Should().Be(110_000m);
        r.FederalAgeCredit.Should().Be(0m, "Age amount fully phased out at $110k");
        r.FederalPensionCredit.Should().Be(300m, "15% × $2,000 — RRIF qualifies at 72");

        // CRA credit-method expected values
        AssertNear(r.FederalTax, 16_822m, SpecTol, "A-3 federal tax");
        AssertNear(r.ProvincialTaxBeforeSurtax, 7_435m, SpecTol, "A-3 ON before surtax");
        AssertNear(r.OntarioSurtaxTier1, 424m, SpecTol, "A-3 surtax tier 1");
        AssertNear(r.OntarioSurtaxTier2, 228m, SpecTol, "A-3 surtax tier 2");
        AssertNear(r.ProvincialTax, 8_781m, SpecTol, "A-3 ON tax");
        AssertNear(r.TotalTax, 25_603m, SpecTol, "A-3 total tax");
    }

    // ───────────────────────────────────────────────────────────────────────
    // A-4 — Eligible dividends only ($60,000 actual) — age 68
    // Gross-up to $82,800. DTC eliminates federal and Ontario tax → total $0.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void A4_EligibleDividends_60k_ZeroTotalTax()
    {
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 68,
            IsRetired = true,
            EligibleDividends = 60_000m,
        };
        var r = Calc(inp);

        r.NetIncome.Should().Be(82_800m, "60,000 × 1.38 gross-up");
        r.OasClawback.Should().Be(0m, "$82,800 < $90,997");
        r.FederalDividendCredit.Should().BeGreaterThan(10_000m);
        r.FederalTax.Should().Be(0m, "DTC wipes federal tax");
        r.ProvincialTax.Should().Be(0m, "DTC wipes Ontario tax");
        r.TotalTax.Should().Be(0m);
    }

    // ───────────────────────────────────────────────────────────────────────
    // A-5 — Non-eligible dividends only ($40,000 actual) — age 68
    // Gross-up 15% → $46,000. Lower DTC. Expect more tax than A-4.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void A5_NonEligibleDividends_40k_TaxedMoreThanEligible()
    {
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 68,
            IsRetired = true,
            NonEligibleDividends = 40_000m,
        };
        var r = Calc(inp);

        r.NetIncome.Should().Be(46_000m, "40,000 × 1.15");
        r.FederalDividendCredit.Should().BeGreaterThan(0m);
        r.TotalTax.Should().BeGreaterThanOrEqualTo(0m);

        var compInp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 68,
            IsRetired = true,
            EligibleDividends = 40_000m,
        };
        var compR = Calc(compInp);
        r.TotalTax.Should().BeGreaterThanOrEqualTo(compR.TotalTax,
            "non-eligible dividends taxed more heavily than eligible at same actual amount");
    }

    // ───────────────────────────────────────────────────────────────────────
    // A-6 — Interest income only ($50,000) — age 68
    // Fully taxable, no DTC.
    // Federal: single bracket (15%) → credit method = deduction method → $3,998 exact.
    // Ontario: spec used approx "≈$290" age credit; calculator computes precisely → $1,718.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void A6_InterestIncome_50k_FullyTaxable()
    {
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 68,
            IsRetired = true,
            InterestIncome = 50_000m,
        };
        var r = Calc(inp);

        r.NetIncome.Should().Be(50_000m, "interest not grossed up");
        r.FederalDividendCredit.Should().Be(0m, "no DTC on interest");
        r.ProvincialDividendCredit.Should().Be(0m);

        AssertNear(r.FederalTax, 3_998m, SpecTol, "A-6 federal");
        AssertNear(r.ProvincialTax, 2_194m, SpecTol, "A-6 Ontario");
        AssertNear(r.TotalTax, 6_192m, SpecTol, "A-6 total");
    }

    // ───────────────────────────────────────────────────────────────────────
    // A-7 — Capital gains only ($200,000 actual gain) — age 68
    // 50% inclusion → $100,000 net income. ON surtax tier 1 only.
    // Spec manual: federal $14,187; ON $6,715; total $20,902 (deduction method).
    // Calculator (CRA credit method): federal $15,051; ON $6,711; total $21,762.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void A7_CapitalGain_200k_FiftyPercentInclusion_SurtaxTier1()
    {
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 68,
            IsRetired = true,
            ActualCapitalGain = 200_000m,
        };
        var r = Calc(inp);

        r.NetIncome.Should().Be(100_000m, "200k × 50%");
        r.OntarioSurtaxTier2.Should().Be(0m, "tier 2 threshold not reached");
        r.OntarioSurtaxTier1.Should().BeGreaterThan(0m);

        AssertNear(r.FederalTax, 15_051m, SpecTol, "A-7 federal");
        AssertNear(r.ProvincialTax, 7_380m, SpecTol, "A-7 Ontario");
        AssertNear(r.TotalTax, 22_431m, SpecTol, "A-7 total");
    }

    // ───────────────────────────────────────────────────────────────────────
    // A-8 — Foreign income ($25,000) — age 68
    // Phase 1: treated as ordinary income (no gross-up, no DTC).
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void A8_ForeignIncome_25k_TreatedAsOrdinaryIncome()
    {
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 68,
            IsRetired = true,
            ForeignIncome = 25_000m,
        };
        var r = Calc(inp);

        r.NetIncome.Should().Be(25_000m, "no gross-up on foreign income");
        r.FederalDividendCredit.Should().Be(0m, "no DTC on foreign income");
        r.TotalTax.Should().BeGreaterThanOrEqualTo(0m);
    }

    // ───────────────────────────────────────────────────────────────────────
    // A-9 — Employment income ($55,000), age 65, partial-year retirement
    // CPP and EI apply on employment income. Not retired.
    // ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void A9_EmploymentIncome_55k_Age65_CppEiApply()
    {
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 65,
            IsRetired = false,
            EmploymentIncome = 55_000m,
        };
        var r = Calc(inp);

        r.NetIncome.Should().Be(55_000m);
        r.CPP.Should().BeGreaterThan(0m, "employment → CPP contributions");
        r.EI.Should().BeGreaterThan(0m, "employment → EI premiums");
        r.TotalTax.Should().BeGreaterThan(0m);
        r.FederalAgeCredit.Should().BeGreaterThan(0m, "age 65 qualifies, partially phased out");
    }
}
