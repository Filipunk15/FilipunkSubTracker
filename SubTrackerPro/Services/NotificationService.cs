using Microsoft.JSInterop;
using SubTrackerPro.Models;

namespace SubTrackerPro.Services;

public class NotificationService
{
    private readonly IJSRuntime _js;
    public NotificationService(IJSRuntime js) => _js = js;

    public async Task<string> GetPermissionAsync()
    {
        try { return await _js.InvokeAsync<string>("stp.getNotifPermission"); }
        catch { return "unsupported"; }
    }

    public async Task<string> RequestPermissionAsync()
    {
        try { return await _js.InvokeAsync<string>("stp.requestNotifPermission"); }
        catch { return "denied"; }
    }

    public async Task NotifyUpcomingAsync(List<Subscription> upcoming)
    {
        if (await GetPermissionAsync() != "granted") return;
        foreach (var sub in upcoming.Where(s => s.DaysUntilNextBilling <= 3))
        {
            var when = sub.DaysUntilNextBilling switch
            {
                0 => "Dnes",
                1 => "Zítra",
                _ => $"Za {sub.DaysUntilNextBilling} dny"
            };
            await _js.InvokeVoidAsync("stp.notify",
                "SubTracker Pro – Blížící se platba",
                $"{when}: {sub.Name} — {sub.Amount:N0} {sub.Currency}");
        }
    }
}
