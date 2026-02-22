using FluentAssertions;
using TaxCalculator.Core;

namespace TaxCalculator.Tests;

public class TaxCalculator2025Tests
{
    [Fact]
    public void SalaryOnly_ON_50k_ComputesExpected_TaxesAndNet()
    {
        var sut = new CalculatorContext(
            taxableYear: 2025,
            age: 40,
            isRetired: false,
            employmentIncome: 50_000m,
            rrspContribution: 0m,
            eligibleDividends: 0m,
            nonEligibleDividends: 0m,
            capitalGains: 0m,
            rrifWithdrawals: 0m,
            pensionIncome: 0m,
            oasReceived: 0m,
            province: "ON");

        sut.Calculate();

        sut.FederalTax.Should().Be(4911.30m);
        sut.ProvincialTax.Should().Be(1881.28m);
        sut.CPP.Should().Be(2766.75m);
        sut.EI.Should().Be(820.00m);
        sut.NetIncome.Should().Be(39620.67m);
        sut.OASClawback.Should().Be(0m);
    }

    [Fact]
    public void OASClawback_AtThreshold_IsZero()
    {
        var sut = new CalculatorContext(
            taxableYear: 2025,
            age: 68,
            isRetired: true,
            employmentIncome: 0m,
            rrspContribution: 0m,
            eligibleDividends: 0m,
            nonEligibleDividends: 0m,
            capitalGains: 0m,
            rrifWithdrawals: 83_454m,
            pensionIncome: 0m,
            oasReceived: 10_000m,
            province: "ON");

        sut.Calculate();

        sut.OASClawback.Should().Be(0m);
        sut.CPP.Should().Be(0m);
        sut.EI.Should().Be(0m);
    }

    [Fact]
    public void OASClawback_1000OverThreshold_Is15PercentOfExcess()
    {
        var sut = new CalculatorContext(
            taxableYear: 2025,
            age: 68,
            isRetired: true,
            employmentIncome: 0m,
            rrspContribution: 0m,
            eligibleDividends: 0m,
            nonEligibleDividends: 0m,
            capitalGains: 0m,
            rrifWithdrawals: 84_454m,
            pensionIncome: 0m,
            oasReceived: 10_000m,
            province: "ON");

        sut.Calculate();

        sut.OASClawback.Should().Be(150.00m);
    }

    [Fact]
    public void Retired_FlagsOut_CPP_EI()
    {
        var sut = new CalculatorContext(
            taxableYear: 2025,
            age: 70,
            isRetired: true,
            employmentIncome: 50_000m,
            rrspContribution: 0m,
            eligibleDividends: 0m,
            nonEligibleDividends: 0m,
            capitalGains: 0m,
            rrifWithdrawals: 0m,
            pensionIncome: 0m,
            oasReceived: 0m,
            province: "ON");

        sut.Calculate();

        sut.CPP.Should().Be(0m);
        sut.EI.Should().Be(0m);
    }

    // ------------------- New recommended tests -------------------

    [Fact]
    public void RetiredAt55_NoDividendsOrCapitalGains()
    {
        var sut = new CalculatorContext(
            taxableYear: 2025,
            age: 55,
            isRetired: false,
            employmentIncome: 175_000m,
            rrspContribution: 10_000m,
            eligibleDividends: 0m,
            nonEligibleDividends: 0m,
            capitalGains: 0m,
            rrifWithdrawals: 0m,
            pensionIncome: 0m,
            oasReceived: 0m,
            province: "ON");

        sut.Calculate();

        // These expected values can be taken from your manual or spreadsheet calculation
        sut.FederalTax.Should().Be(30_807.55m);
        sut.ProvincialTax.Should().Be(17_483.84m);
        sut.CPP.Should().Be(4_430.10m);
        sut.EI.Should().Be(1_077.48m);

        // NetIncome should subtract RRSP contributions once
        sut.NetIncome.Should().Be(111_201.03m);
        sut.OASClawback.Should().Be(0m);
    }

    /*[Fact]
    public void DividendsAndCapitalGains_AffectTaxCredits()
    {
        var sut = new CalculatorContext(
            taxableYear: 2025,
            age: 50,
            isRetired: false,
            employmentIncome: 100_000m,
            rrspContribution: 0m,
            eligibleDividends: 10_000m,
            nonEligibleDividends: 5_000m,
            capitalGains: 8_000m,
            rrifWithdrawals: 0m,
            pensionIncome: 0m,
            oasReceived: 0m,
            province: "ON");

        sut.Calculate();

        // Check that Federal/Provincial taxes are reduced by dividend credits
        sut.FederalTax.Should().BeLessThan(ComputeProgressiveTax(100_000m + 10_000m * 1.38m + 5_000m * 1.15m,
            _tables.Federal.BaseRates.Brackets, _tables.Federal.BaseRates.Rates));
        sut.ProvincialTax.Should().BeLessThan(ComputeProgressiveTax(100_000m + 10_000m * 1.38m + 5_000m * 1.15m,
            sut.GetProvincePolicy().BaseRates.Brackets, sut.GetProvincePolicy().BaseRates.Rates));
    }*/
}
