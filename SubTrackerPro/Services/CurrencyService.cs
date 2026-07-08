using System.Net.Http.Json;

namespace SubTrackerPro.Services;

public class CurrencyService
{
    private readonly HttpClient _http;
    public CurrencyService(HttpClient http) => _http = http;

    public async Task<Dictionary<string, decimal>> GetRatesAsync(string baseCurrency, IEnumerable<string> symbols)
    {
        var symbolList = symbols.Where(s => s != baseCurrency).Distinct().ToList();
        if (!symbolList.Any()) return new();

        var query = $"api/exchange-rates?baseCurrency={Uri.EscapeDataString(baseCurrency)}&symbols={Uri.EscapeDataString(string.Join(",", symbolList))}";
        var response = await _http.GetAsync(query);
        if (!response.IsSuccessStatusCode) return new();

        return await response.Content.ReadFromJsonAsync<Dictionary<string, decimal>>() ?? new();
    }
}