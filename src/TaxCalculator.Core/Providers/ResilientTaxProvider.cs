using TaxCalculator.Core.Providers;
using TaxCalculator.Tables;
namespace TaxCalculator;
// NOT USED: 
// This is a fallback provider that tries to load tax tables from JSON,
// but if it fails (e.g., file not found, invalid format), it falls back to hardcoded 2025 tables.
// This allows the application to continue functioning even if the external data source is unavailable or corrupted.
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
