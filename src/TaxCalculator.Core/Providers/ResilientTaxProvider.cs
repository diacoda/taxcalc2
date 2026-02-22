using TaxCalculator.Core.Providers;
using TaxCalculator.Tables;
namespace TaxCalculator;

public sealed class ResilientTaxTablesProvider : ITaxTablesProvider
{
    private readonly ITaxTablesProvider _primary;
    private readonly ITaxTablesProvider _fallback;

    public ResilientTaxTablesProvider(string jsonPath)
    {
        _primary = new JsonTaxTablesProvider(jsonPath);
        _fallback = TaxTables2025Provider.Default; // in-memory 2025
    }

    public TaxTables Get()
    {
        try { return _primary.Get(); }
        catch { return _fallback.Get(); }
    }
}
