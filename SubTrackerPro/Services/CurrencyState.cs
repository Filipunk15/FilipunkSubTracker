using System.Net.Http.Json;

namespace SubTrackerPro.Services;

public class CurrencyState
{
    private readonly IHttpClientFactory _factory;
    private readonly Dictionary<string, decimal> _rates = new();
    private bool _profileLoaded;

    public string PreferredCurrency { get; private set; } = "CZK";

    public CurrencyState(IHttpClientFactory factory) => _factory = factory;

    public async Task EnsureLoadedAsync(IEnumerable<string> currenciesInUse)
    {
        var http = _factory.CreateClient("API");

        if (!_profileLoaded)
        {
            var profileResponse = await http.GetAsync("api/account/profile");
            if (profileResponse.IsSuccessStatusCode)
            {
                var profile = await profileResponse.Content.ReadFromJsonAsync<ProfileDto>();
                PreferredCurrency = profile?.PreferredCurrency ?? "CZK";
            }
            _profileLoaded = true;
        }

        var missing = currenciesInUse
            .Where(c => c != PreferredCurrency && !_rates.ContainsKey(c))
            .Distinct()
            .ToList();
        if (!missing.Any()) return;

        var query = $"api/exchange-rates?baseCurrency={Uri.EscapeDataString(PreferredCurrency)}&symbols={Uri.EscapeDataString(string.Join(",", missing))}";
        var response = await http.GetAsync(query);
        if (response.IsSuccessStatusCode)
        {
            var newRates = await response.Content.ReadFromJsonAsync<Dictionary<string, decimal>>() ?? new();
            foreach (var kv in newRates) _rates[kv.Key] = kv.Value;
        }
    }

    public decimal? Convert(decimal amount, string fromCurrency)
    {
        if (fromCurrency == PreferredCurrency) return amount;
        return _rates.TryGetValue(fromCurrency, out var rate) && rate != 0
            ? amount / rate
            : null; // kurz nedostupný
    }

    private class ProfileDto
    {
        public string PreferredCurrency { get; set; } = "CZK";
    }
}