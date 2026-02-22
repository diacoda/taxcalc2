namespace TaxCalculator.Tables;

public class TaxTables
{
    public FederalPolicy Federal { get; set; }
    public Dictionary<string, ProvincialPolicy> Provinces { get; set; }
    public PayrollPolicy Payroll { get; set; }
    public OasPolicy OAS { get; set; }
}
