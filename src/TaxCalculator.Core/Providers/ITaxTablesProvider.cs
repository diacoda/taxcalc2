using TaxCalculator.Tables;

namespace TaxCalculator.Core.Providers;

public interface ITaxTablesProvider
{
    TaxTables Get();
}
