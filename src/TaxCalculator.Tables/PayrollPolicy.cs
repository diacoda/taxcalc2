namespace TaxCalculator.Tables;

public sealed class PayrollPolicy
{
    public decimal CppBasicExemption { get; init; }   // $3,500
    public decimal Ympe              { get; init; }   // Year's Maximum Pensionable Earnings (CPP base ceiling)
    public decimal Yampe             { get; init; }   // CPP2 ceiling
    public decimal CppEmployeeRate   { get; init; }   // 5.95%
    public decimal Cpp2EmployeeRate  { get; init; }   // 4.00%
    public decimal EiMie             { get; init; }   // Maximum Insurable Earnings
    public decimal EiEmployeeRate    { get; init; }   // 1.64% / 1.66% depending on year
}
