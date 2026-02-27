using System.Text.Json;
using System.Text.Json.Serialization;
using TaxCalculator.Tables;

namespace TaxCalculator.Core.Providers;

/// <summary>
/// Loads <see cref="TaxTables"/> from a JSON file on disk with basic validation.
/// The JSON structure mirrors the TaxTables/FederalPolicy/ProvincialPolicy models.
/// </summary>
public sealed class JsonTaxTablesProvider : ITaxTablesProvider
{
    private readonly string _path;
    private readonly Lazy<TaxTables> _lazy;

    public JsonTaxTablesProvider(string path)
    {
        _path = path ?? throw new ArgumentNullException(nameof(path));
        _lazy = new Lazy<TaxTables>(LoadInternal, isThreadSafe: true);
    }

    public TaxTables Get() => _lazy.Value;

    private TaxTables LoadInternal()
    {
        if (!File.Exists(_path))
            throw new FileNotFoundException($"Tax tables JSON not found: {_path}");

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };

        var json = File.ReadAllText(_path);
        var tables = JsonSerializer.Deserialize<TaxTables>(json, options)
            ?? throw new InvalidOperationException("Failed to deserialize TaxTables.");

        Validate(tables);
        return tables;
    }

    private static void Validate(TaxTables t)
    {
        if (t.OntarioHealthPremium is null)
            throw new InvalidOperationException("OntarioHealthPremium policy missing.");
        if (t.Federal is null)
            throw new InvalidOperationException("Federal policy missing.");
        if (t.Payroll is null)
            throw new InvalidOperationException("Payroll policy missing.");
        if (t.OAS is null)
            throw new InvalidOperationException("OAS policy missing.");
        if (t.Provinces is null || t.Provinces.Count == 0)
            throw new InvalidOperationException("No provinces configured.");

        // Bracket/rate length check: rates must be brackets + 1
        static void CheckTable(RateTable bt, string who)
        {
            if (bt?.Brackets is null || bt.Rates is null)
                throw new InvalidOperationException($"{who}: missing brackets/rates.");
            if (bt.Rates.Length != bt.Brackets.Length + 1)
                throw new InvalidOperationException($"{who}: rates.Length must be brackets.Length + 1.");
        }

        CheckTable(t.Federal.BaseRates, "Federal.BaseRates");

        foreach (var kvp in t.Provinces)
        {
            var code = kvp.Key;
            var prov = kvp.Value;
            if (prov is null)
                throw new InvalidOperationException($"Province[{code}] is null.");
            if (string.IsNullOrWhiteSpace(prov.ProvinceCode))
                throw new InvalidOperationException($"Province[{code}] has empty ProvinceCode.");
            CheckTable(prov.BaseRates, $"Province[{code}].BaseRates");
            if (prov.BasicCreditRate < 0 || prov.BasicCreditRate > 1)
                throw new InvalidOperationException($"Province[{code}].BasicCreditRate must be in [0,1].");
        }

        if (t.Federal.LowestRateForCredits <= 0 || t.Federal.LowestRateForCredits > 1)
            throw new InvalidOperationException("Federal.LowestRateForCredits must be a fraction (0..1].");

        // Light sanity: expect at least ON or BC for 2025
        if (!t.Provinces.ContainsKey("ON") && !t.Provinces.ContainsKey("BC"))
            throw new InvalidOperationException("Expected at least ON or BC in the tables.");
    }
}
