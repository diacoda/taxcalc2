using TaxCalculator.Core;
using TaxCalculator.Core.Providers;
using TaxCalculator.Tables;
using Xunit;

namespace TaxCalculator.Tests;

/// <summary>
/// Shared helpers for all tax test classes.
/// All spec cases use 2024 Ontario tables.
/// </summary>
public abstract class TestBase
{
    protected static readonly TaxTables Tables2024 = TaxTables2024Provider.Default.Get();
    protected static readonly TaxTables Tables2025 = TaxTables2025Provider.Default.Get();

    // Tolerance values
    protected const decimal SpecTol = 1.00m;   // ±$5  — spec-verified expected values
    protected const decimal TightTol = 0.50m;   // ±$0.50 — boundary precision tests
    protected const decimal WideTol = 5.00m;  // ±$50 — approximated spec workings

    /// <summary>Helper: build a standard retired-age-72 Ontario input for 2024.</summary>
    protected static TaxInput Retired72(
        decimal rrif = 0m, decimal cpp = 0m, decimal oas = 0m,
        decimal eligibleDiv = 0m, decimal nonEligibleDiv = 0m,
        decimal capitalGain = 0m, decimal interest = 0m,
        decimal foreignIncome = 0m, decimal dbPension = 0m,
        decimal rrsp = 0m, decimal splitOut = 0m, decimal splitIn = 0m)
        => new()
        {
            TaxYear = 2024,
            Province = "ON",
            Age = 72,
            IsRetired = true,
            RrifWithdrawal = rrif,
            CppBenefits = cpp,
            OasReceived = oas,
            EligibleDividends = eligibleDiv,
            NonEligibleDividends = nonEligibleDiv,
            ActualCapitalGain = capitalGain,
            InterestIncome = interest,
            ForeignIncome = foreignIncome,
            DbPension = dbPension,
            RrspContribution = rrsp,
            PensionSplitTransferOut = splitOut,
            PensionSplitReceived = splitIn,
        };

    protected static TaxResult Calc(TaxInput input, TaxTables? tables = null)
        => Core.TaxCalculator.Calculate(input, tables ?? Tables2024);

    protected static void AssertNear(decimal actual, decimal expected, decimal tolerance, string field)
        => Assert.InRange(actual, expected - tolerance, expected + tolerance);
}
