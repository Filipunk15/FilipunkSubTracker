using System.Net.Http.Json;
using Microsoft.Extensions.Localization;
using SubTrackerPro.Models;
using SubTrackerPro.Resources;

namespace SubTrackerPro.Services;

public class SharingService
{
    private readonly HttpClient _http;
    private readonly IStringLocalizer<SharedResources> _loc;

    public SharingService(HttpClient http, IStringLocalizer<SharedResources> loc)
    {
        _http = http;
        _loc = loc;
    }

    public async Task<(bool Ok, string? Error)> InviteAsync(Guid subscriptionId, string email, decimal? customPercentage)
    {
        var response = await _http.PostAsJsonAsync("api/sharing/invite", new
        {
            subscriptionId,
            invitedEmail = email,
            customPercentage
        });

        if (response.IsSuccessStatusCode) return (true, null);

        var err = await SafeReadError(response);
        return (false, err);
    }

    public async Task<List<ShareItem>> GetReceivedAsync()
    {
        var response = await _http.GetAsync("api/sharing/received");
        if (!response.IsSuccessStatusCode) return new();
        return await response.Content.ReadFromJsonAsync<List<ShareItem>>() ?? new();
    }

    public async Task<List<ShareItem>> GetSentAsync()
    {
        var response = await _http.GetAsync("api/sharing/sent");
        if (!response.IsSuccessStatusCode) return new();
        return await response.Content.ReadFromJsonAsync<List<ShareItem>>() ?? new();
    }

    public async Task<bool> RespondAsync(Guid shareId, bool accept)
    {
        var response = await _http.PostAsJsonAsync($"api/sharing/{shareId}/respond", new { accept });
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> CancelAsync(Guid shareId)
    {
        var response = await _http.DeleteAsync($"api/sharing/{shareId}");
        return response.IsSuccessStatusCode;
    }

    private async Task<string> SafeReadError(HttpResponseMessage response)
    {
        try
        {
            var err = await response.Content.ReadFromJsonAsync<ErrorDto>();
            return err?.Error ?? string.Format(_loc["ErrorWithCode"], (int)response.StatusCode);
        }
        catch
        {
            return string.Format(_loc["ErrorWithCode"], (int)response.StatusCode);
        }
    }

    private class ErrorDto { public string? Error { get; set; } }
}