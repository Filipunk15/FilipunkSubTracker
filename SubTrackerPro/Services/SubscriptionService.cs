using SubTrackerPro.Models;
using System.Net.Http.Json;

namespace SubTrackerPro.Services;

public class SubscriptionService
{
    private readonly HttpClient _http;
    private List<Subscription>? _cache;

    public SubscriptionService(HttpClient http) => _http = http;

    public async Task<List<Subscription>> GetAllAsync()
    {
        if (_cache == null)
        {
            var response = await _http.GetAsync("api/subscriptions");
            _cache = response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<List<Subscription>>() ?? new()
                : new();
        }
        return _cache.OrderBy(s => s.NextBillingDate).ToList();
    }

    public async Task<List<Subscription>> GetActiveAsync()
    {
        var all = await GetAllAsync();
        return all.Where(s => s.IsActive).ToList();
    }

    public async Task<Subscription?> GetByIdAsync(Guid id)
    {
        var all = await GetAllAsync();
        return all.FirstOrDefault(s => s.Id == id);
    }

    public async Task<bool> AddAsync(Subscription sub)
    {
        if (sub.Id == Guid.Empty) sub.Id = Guid.NewGuid();
        var response = await _http.PostAsJsonAsync("api/subscriptions", sub);
        if (!response.IsSuccessStatusCode) return false;
        InvalidateCache();
        return true;
    }

    public async Task<bool> UpdateAsync(Subscription sub)
    {
        var response = await _http.PutAsJsonAsync($"api/subscriptions/{sub.Id}", sub);
        if (!response.IsSuccessStatusCode) return false;
        InvalidateCache();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var response = await _http.DeleteAsync($"api/subscriptions/{id}");
        if (!response.IsSuccessStatusCode) return false;
        InvalidateCache();
        return true;
    }

    public async Task<List<Subscription>> GetUpcomingAsync(int days = 7)
    {
        var all = await GetActiveAsync();
        return all.Where(s => s.DaysUntilNextBilling is >= 0 and <= 999
                           && s.DaysUntilNextBilling <= days)
                  .OrderBy(s => s.DaysUntilNextBilling)
                  .ToList();
    }

    public async Task<List<Subscription>> GetOverdueAsync()
    {
        var all = await GetActiveAsync();
        return all.Where(s => s.DaysUntilNextBilling < 0).ToList();
    }

    public async Task<decimal> GetTotalMonthlyAsync()
    {
        var all = await GetActiveAsync();
        return all.Sum(s => s.MonthlyEquivalent);
    }

    public async Task<Dictionary<string, decimal>> GetByCategoryAsync()
    {
        var all = await GetActiveAsync();
        return all.GroupBy(s => s.Category)
                  .ToDictionary(g => g.Key, g => g.Sum(s => s.MonthlyEquivalent));
    }

    public async Task<List<GroupSharedSubscription>> GetGroupSharedAsync()
    {
        var response = await _http.GetAsync("api/subscriptions/group-shared");
        if (!response.IsSuccessStatusCode) return new();
        return await response.Content.ReadFromJsonAsync<List<GroupSharedSubscription>>() ?? new();
    }

    private void InvalidateCache() => _cache = null;
}