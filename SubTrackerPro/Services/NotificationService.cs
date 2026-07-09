using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using SubTrackerPro.Models;
using SubTrackerPro.Resources;

namespace SubTrackerPro.Services;

public class NotificationService
{
    private readonly IJSRuntime _js;
    private readonly IStringLocalizer<SharedResources> _loc;

    public NotificationService(IJSRuntime js, IStringLocalizer<SharedResources> loc)
    {
        _js = js;
        _loc = loc;
    }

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
                0 => _loc["Today"].Value,
                1 => _loc["Tomorrow"].Value,
                _ => string.Format(_loc["InDaysBrowserNotif"], sub.DaysUntilNextBilling)
            };
            await _js.InvokeVoidAsync("stp.notify",
                _loc["PushNotifTitle"].Value,
                $"{when}: {sub.Name} — {sub.Amount:N0} {sub.Currency}");
        }
    }
}