using TaxCalculator.Core;
namespace TaxCalculator;

class Program
{
    static void Main(string[] args)
    {
        var scenarios = new List<(string Name, CalculatorContext calculator)>
        {
            ("Retired at 55 with no dividends and capital gains", new CalculatorContext(
                taxableYear: 2025,
                age: 55,
                isRetired: true,
                employmentIncome: 60000,
                rrspContribution: 0,
                eligibleDividends: 0,
                nonEligibleDividends: 0,
                capitalGains: 25000,
                rrifWithdrawals: 0,
                pensionIncome: 0,
                oasReceived: 0,
                province: "ON"
            ))
        };

        foreach (var (name, calculator) in scenarios)
        {
            calculator.Calculate();

            Console.WriteLine($"\n=== Scenario: {name} ===");
            Console.WriteLine($"Age: {calculator.Age}");
            Console.WriteLine($"Federal Tax: {calculator.FederalTax:C}");
            Console.WriteLine($"Provincial Tax: {calculator.ProvincialTax:C}");
            Console.WriteLine($"CPP: {calculator.CPP:C}");
            Console.WriteLine($"EI: {calculator.EI:C}");
            Console.WriteLine($"Net Income: {calculator.NetIncome:C}");
        }
    }
}
