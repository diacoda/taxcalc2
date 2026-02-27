using TaxCalculator.Core;
using TaxCalculator.Core.Providers;
using TaxCalculator.Tables;
using FluentAssertions;
using Xunit;

namespace TaxCalculator.Tests;

/// <summary>
/// Core unit tests for the internal calculator methods.
/// Tests the progressive tax engine, marginal rate helper, CPP/EI, OAS, and credit rules.
/// </summary>
public sealed class CoreUnitTests
{
    // ── Progressive tax engine ───────────────────────────────────────────────

    [Fact]
    public void ProgressiveTax_ZeroIncome_ReturnsZero()
    {
        var table = new RateTable { Brackets = [50_000m], Rates = [0.15m, 0.205m] };
        Core.TaxCalculator.ProgressiveTax(0m, table).Should().Be(0m);
    }

    [Fact]
    public void ProgressiveTax_WithinFirstBracket_CorrectTax()
    {
        var table = new RateTable { Brackets = [55_867m], Rates = [0.15m, 0.205m] };
        Core.TaxCalculator.ProgressiveTax(30_000m, table).Should().Be(4_500m);
    }

    [Fact]
    public void ProgressiveTax_ExactBracketBoundary_CorrectTax()
    {
        var table = new RateTable { Brackets = [55_867m], Rates = [0.15m, 0.205m] };
        Core.TaxCalculator.ProgressiveTax(55_867m, table).Should().Be(55_867m * 0.15m);
    }

    [Fact]
    public void ProgressiveTax_AboveBracket_CorrectTax()
    {
        var table = new RateTable { Brackets = [50_000m], Rates = [0.15m, 0.25m] };
        // 50,000 × 15% + 20,000 × 25% = 7,500 + 5,000 = 12,500
        Core.TaxCalculator.ProgressiveTax(70_000m, table).Should().Be(12_500m);
    }

    [Fact]
    public void ProgressiveTax_MultipleBrackets_CorrectTax()
    {
        // Federal 2024 style
        var table = new RateTable
        {
            Brackets = [55_867m, 111_733m],
            Rates = [0.15m, 0.205m, 0.26m]
        };
        decimal expected = 55_867m * 0.15m + (111_733m - 55_867m) * 0.205m + (120_000m - 111_733m) * 0.26m;
        Core.TaxCalculator.ProgressiveTax(120_000m, table).Should().BeApproximately(expected, 0.01m);
    }

    [Fact]
    public void ProgressiveTax_InvalidTable_Throws()
    {
        var bad = new RateTable { Brackets = [50_000m], Rates = [0.15m] }; // must have 2 rates for 1 bracket
        var act = () => Core.TaxCalculator.ProgressiveTax(10_000m, bad);
        act.Should().Throw<ArgumentException>();
    }

    // ── Marginal rate helper ─────────────────────────────────────────────────

    [Fact]
    public void MarginalRate_FirstBracket()
    {
        var table = new RateTable { Brackets = [55_867m, 111_733m], Rates = [0.15m, 0.205m, 0.26m] };
        Core.TaxCalculator.MarginalRate(30_000m, table).Should().Be(0.15m);
    }

    [Fact]
    public void MarginalRate_SecondBracket()
    {
        var table = new RateTable { Brackets = [55_867m, 111_733m], Rates = [0.15m, 0.205m, 0.26m] };
        Core.TaxCalculator.MarginalRate(80_000m, table).Should().Be(0.205m);
    }

    [Fact]
    public void MarginalRate_TopBracket()
    {
        var table = new RateTable { Brackets = [55_867m, 111_733m], Rates = [0.15m, 0.205m, 0.26m] };
        Core.TaxCalculator.MarginalRate(500_000m, table).Should().Be(0.26m);
    }

    // ── Room to next bracket ────────────────────────────────────────────────

    [Fact]
    public void RoomToNextBracket_WithinFirstBracket()
    {
        var table = new RateTable { Brackets = [55_867m], Rates = [0.15m, 0.205m] };
        Core.TaxCalculator.RoomToNextBracket(30_000m, table).Should().Be(25_867m);
    }

    [Fact]
    public void RoomToNextBracket_InTopBracket_ReturnsZero()
    {
        var table = new RateTable { Brackets = [55_867m], Rates = [0.15m, 0.205m] };
        Core.TaxCalculator.RoomToNextBracket(200_000m, table).Should().Be(0m);
    }

    // ── OAS clawback ────────────────────────────────────────────────────────

    [Fact]
    public void OasClawback_BelowThreshold_Zero()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 72,
            IsRetired = true,
            RrifWithdrawal = 50_000m,
            OasReceived = 8_700m
        };
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.OasClawback.Should().Be(0m);
    }

    [Fact]
    public void OasClawback_AtExactThreshold_Zero()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 72,
            IsRetired = true,
            RrifWithdrawal = 82_297m,
            OasReceived = 8_700m
        };
        // NI = 82,297 + 8,700 = 90,997 (at threshold)
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.OasClawback.Should().Be(0m);
    }

    [Fact]
    public void OasClawback_AboveThreshold_FifteenPercent()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 72,
            IsRetired = true,
            RrifWithdrawal = 100_000m,
            OasReceived = 8_700m
        };
        // NI = 108,700. Clawback = (108,700 − 90,997) × 15% = $2,655.45
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.OasClawback.Should().BeApproximately((108_700m - 90_997m) * 0.15m, 0.01m);
    }

    [Fact]
    public void OasClawback_CappedAtGrossOas()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 72,
            IsRetired = true,
            RrifWithdrawal = 200_000m,
            OasReceived = 8_700m
        };
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.OasClawback.Should().Be(8_700m, "capped at gross OAS received");
    }

    // ── Pension credit eligibility ───────────────────────────────────────────

    [Fact]
    public void PensionCredit_RrifUnder65_NoCredit()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 62,
            IsRetired = true,
            RrifWithdrawal = 50_000m
        };
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.FederalPensionCredit.Should().Be(0m, "RRIF under 65 does not qualify");
    }

    [Fact]
    public void PensionCredit_Rrif65Plus_Qualifies()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 65,
            IsRetired = true,
            RrifWithdrawal = 50_000m
        };
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.FederalPensionCredit.Should().Be(300m, "15% × $2,000 = $300");
    }

    [Fact]
    public void PensionCredit_DbPension_AnyAge()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 55,
            IsRetired = true,
            DbPension = 30_000m
        };
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.FederalPensionCredit.Should().Be(300m, "DB pension qualifies at any age");
    }

    [Fact]
    public void PensionCredit_CppAndOas_Excluded()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 72,
            IsRetired = true,
            CppBenefits = 10_000m,
            OasReceived = 8_700m
        };
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.FederalPensionCredit.Should().Be(0m, "CPP and OAS do not qualify");
    }

    [Fact]
    public void PensionCredit_PensionSplitReceived_AlwaysQualifies()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 60,
            IsRetired = true,
            PensionSplitReceived = 20_000m
        };
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.FederalPensionCredit.Should().Be(300m, "pension split received always qualifies");
    }

    // ── CPP calculation ──────────────────────────────────────────────────────

    [Fact]
    public void Cpp_BelowBasicExemption_Zero()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 40,
            IsRetired = false,
            EmploymentIncome = 3_000m
        };
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.CPP.Should().Be(0m, "below basic exemption $3,500");
    }

    [Fact]
    public void Cpp_AtYmpe_CorrectBase()
    {
        var tables = TaxTables2024Provider.Default.Get();
        // YMPE $68,500. CPP = (68,500 − 3,500) × 5.95% = 65,000 × 5.95% = $3,867.50
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 40,
            IsRetired = false,
            EmploymentIncome = 68_500m
        };
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.CPP.Should().BeApproximately(65_000m * 0.0595m, 0.01m);
    }

    [Fact]
    public void Cpp_AboveYampe_IncludesCpp2()
    {
        var tables = TaxTables2024Provider.Default.Get();
        // YMPE $68,500; YAMPE $73,200
        // Base: (68,500 − 3,500) × 5.95% = 65,000 × 5.95% = $3,867.50
        // CPP2: (73,200 − 68,500) × 4% = 4,700 × 4% = $188
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 40,
            IsRetired = false,
            EmploymentIncome = 80_000m
        };
        var r = Core.TaxCalculator.Calculate(inp, tables);
        decimal expected = (65_000m * 0.0595m) + (4_700m * 0.04m);
        r.CPP.Should().BeApproximately(expected, 0.01m);
    }

    [Fact]
    public void Cpp_Retired_Zero()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 70,
            IsRetired = true,
            EmploymentIncome = 50_000m
        };
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.CPP.Should().Be(0m, "IsRetired suppresses CPP");
        r.EI.Should().Be(0m);
    }

    // ── EI calculation ───────────────────────────────────────────────────────

    [Fact]
    public void Ei_CappedAtMie()
    {
        var tables = TaxTables2024Provider.Default.Get();
        // MIE $63,200. EI = 63,200 × 1.66% = $1,049.12
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 40,
            IsRetired = false,
            EmploymentIncome = 100_000m
        };
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.EI.Should().BeApproximately(63_200m * 0.0166m, 0.01m);
    }

    // ── Dividend gross-up ────────────────────────────────────────────────────

    [Fact]
    public void EligibleDividend_GrossUp_38Percent()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 50,
            IsRetired = false,
            EligibleDividends = 10_000m
        };
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.NetIncome.Should().Be(13_800m, "10,000 × 1.38");
    }

    [Fact]
    public void NonEligibleDividend_GrossUp_15Percent()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 50,
            IsRetired = false,
            NonEligibleDividends = 10_000m
        };
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.NetIncome.Should().Be(11_500m, "10,000 × 1.15");
    }

    // ── Capital gains 50% inclusion ─────────────────────────────────────────

    [Fact]
    public void CapitalGain_50PercentInclusion()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 50,
            IsRetired = false,
            ActualCapitalGain = 100_000m
        };
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.NetIncome.Should().Be(50_000m, "100,000 × 50% inclusion");
    }

    // ── RRSP deduction ───────────────────────────────────────────────────────

    [Fact]
    public void RrspContribution_ReducesNetIncome()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inpBase = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 50,
            IsRetired = false,
            EmploymentIncome = 80_000m
        };
        var rBase = Core.TaxCalculator.Calculate(inpBase, tables);

        var inpRrsp = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 50,
            IsRetired = false,
            EmploymentIncome = 80_000m,
            RrspContribution = 10_000m
        };
        var rRrsp = Core.TaxCalculator.Calculate(inpRrsp, tables);

        rRrsp.NetIncome.Should().Be(rBase.NetIncome - 10_000m);
        rRrsp.FederalTax.Should().BeLessThan(rBase.FederalTax, "RRSP reduces taxable income");
    }

    // ── Province validation ──────────────────────────────────────────────────

    [Fact]
    public void UnsupportedProvince_Throws()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inp = new TaxInput
        {
            TaxYear = 2024,
            Province = "QC",
            Age = 50,
            IsRetired = false,
            EmploymentIncome = 50_000m
        };
        var act = () => Core.TaxCalculator.Calculate(inp, tables);
        act.Should().Throw<NotSupportedException>()
            .WithMessage("*QC*");
    }

    // ── 2025 tables smoke tests ──────────────────────────────────────────────

    [Fact]
    public void Tables2025_OasThreshold_93454()
        => TaxTables2025Provider.Default.Get().OAS.Threshold.Should().Be(93_454m);

    [Fact]
    public void Tables2025_Federal_LowestRate_14_5_Percent()
        => TaxTables2025Provider.Default.Get().Federal.LowestRateForCredits.Should().Be(0.145m);

    [Fact]
    public void Tables2025_BpaPhaseout_Configured()
    {
        var fed = TaxTables2025Provider.Default.Get().Federal;
        fed.BpaPhaseoutStart.Should().BeGreaterThan(0m);
        fed.BpaPhaseoutEnd.Should().BeGreaterThan(fed.BpaPhaseoutStart);
    }

    [Fact]
    public void Tables2025_SalaryOnly_ON_50k()
    {
        var tables = TaxTables2025Provider.Default.Get();
        var inp = new TaxInput
        {
            TaxYear = 2025,
            Province = "ON",
            Age = 40,
            IsRetired = false,
            EmploymentIncome = 50_000m,
        };
        var r = Core.TaxCalculator.Calculate(inp, tables);
        r.FederalTax.Should().BeGreaterThan(0m);
        r.ProvincialTax.Should().BeGreaterThan(0m);
        r.CPP.Should().BeGreaterThan(0m);
        r.EI.Should().BeGreaterThan(0m);
    }

    // ── Pension split affects net income correctly ───────────────────────────

    [Fact]
    public void PensionSplitTransferOut_ReducesNetIncome()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inpFull = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 72,
            IsRetired = true,
            RrifWithdrawal = 80_000m
        };
        var rFull = Core.TaxCalculator.Calculate(inpFull, tables);

        var inpSplit = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 72,
            IsRetired = true,
            RrifWithdrawal = 80_000m,
            PensionSplitTransferOut = 20_000m
        };
        var rSplit = Core.TaxCalculator.Calculate(inpSplit, tables);

        rSplit.NetIncome.Should().Be(rFull.NetIncome - 20_000m);
        rSplit.FederalTax.Should().BeLessThan(rFull.FederalTax);
    }

    [Fact]
    public void PensionSplitReceived_IncreasesNetIncome()
    {
        var tables = TaxTables2024Provider.Default.Get();
        var inpBase = new TaxInput { TaxYear = 2024, Province = "ON", Age = 70, IsRetired = true };
        var rBase = Core.TaxCalculator.Calculate(inpBase, tables);

        var inpRcvd = new TaxInput
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 70,
            IsRetired = true,
            PensionSplitReceived = 15_000m
        };
        var rRcvd = Core.TaxCalculator.Calculate(inpRcvd, tables);

        rRcvd.NetIncome.Should().Be(rBase.NetIncome + 15_000m);
        rRcvd.FederalPensionCredit.Should().BeGreaterThan(0m, "split received is pension-eligible");
    }
}
