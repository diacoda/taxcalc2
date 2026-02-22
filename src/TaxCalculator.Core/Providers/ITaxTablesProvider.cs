using TaxCalculator.Tables;
namespace TaxCalculator.Core.Providers;

// --- Provider interface (allows 2025, 2026, etc.) ---
public interface ITaxTablesProvider
{
    TaxTables Get();
}
