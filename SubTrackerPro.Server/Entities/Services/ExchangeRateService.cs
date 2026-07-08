using Microsoft.Extensions.Caching.Memory;

namespace SubTrackerPro.Server.Services;

public interface IExchangeRateService
{
    Task<Dictionary<string, decimal>> GetRatesAsync(string baseCurrency, IEnumerable<string> symbols);
}

public class ExchangeRateService : IExchangeRateService
{
    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;

    public ExchangeRateService(HttpClient http, IMemoryCache cache)
    {
        _http = http;
        _cache = cache;
    }

    public async Task<Dictionary<string, decimal>> GetRatesAsync(string baseCurrency, IEnumerable<string> symbols)
    {
        var symbolList = symbols.Where(s => s != baseCurrency).Distinct().ToList();
        if (!symbolList.Any()) return new();

        var cacheKey = $"rates_{baseCurrency}_{string.Join(",", symbolList.OrderBy(x => x))}";
        if (_cache.TryGetValue(cacheKey, out Dictionary<string, decimal>? cached) && cached != null)
            return cached;

        var symbolsParam = string.Join(",", symbolList);
        var url = $"https://api.frankfurter.dev/v1/latest?base={baseCurrency}&symbols={symbolsParam}";

        try
        {
            var response = await _http.GetFromJsonAsync<FrankfurterResponse>(url);
            var rates = response?.Rates ?? new();
            _cache.Set(cacheKey, rates, TimeSpan.FromHours(12));
            return rates;
        }
        catch
        {
            return new(); // výpadek API – konverze se pro chybějící měny přeskočí
        }
    }

    private class FrankfurterResponse
    {
        public Dictionary<string, decimal> Rates { get; set; } = new();
    }
}