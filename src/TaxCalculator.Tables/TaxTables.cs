namespace TaxCalculator.Tables;

public sealed class TaxTables
{
    public int TaxYear { get; init; }
    public OntarioHealthPremiumPolicy OntarioHealthPremium { get; init; } = new();
    public FederalPolicy Federal { get; init; } = new();
    public Dictionary<string, ProvincialPolicy> Provinces { get; init; } = new();
    public PayrollPolicy Payroll { get; init; } = new();
    public OasPolicy OAS { get; init; } = new();
}
