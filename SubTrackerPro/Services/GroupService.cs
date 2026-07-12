using System.Net.Http.Json;
using Microsoft.Extensions.Localization;
using SubTrackerPro.Models;
using SubTrackerPro.Resources;

namespace SubTrackerPro.Services;

public class GroupService
{
    private readonly HttpClient _http;
    private readonly IStringLocalizer<SharedResources> _loc;

    public GroupService(HttpClient http, IStringLocalizer<SharedResources> loc)
    {
        _http = http;
        _loc = loc;
    }

    public async Task<(bool Ok, Guid? Id, string? Error)> CreateGroupAsync(string name)
    {
        var response = await _http.PostAsJsonAsync("api/groups", new { name });
        if (!response.IsSuccessStatusCode) return (false, null, await SafeReadError(response));

        var result = await response.Content.ReadFromJsonAsync<CreateGroupResult>();
        return (true, result?.Id, null);
    }

    public async Task<List<GroupSummary>> GetMyGroupsAsync()
    {
        var response = await _http.GetAsync("api/groups");
        if (!response.IsSuccessStatusCode) return new();
        return await response.Content.ReadFromJsonAsync<List<GroupSummary>>() ?? new();
    }

    public async Task<GroupDetail?> GetGroupDetailAsync(Guid id)
    {
        var response = await _http.GetAsync($"api/groups/{id}");
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<GroupDetail>();
    }

    public async Task<(bool Ok, string? Error)> InviteMemberAsync(Guid groupId, string email)
    {
        var response = await _http.PostAsJsonAsync($"api/groups/{groupId}/invite", new { email });
        if (response.IsSuccessStatusCode) return (true, null);
        return (false, await SafeReadError(response));
    }

    public async Task<bool> RespondToInviteAsync(Guid groupId, bool accept)
    {
        var response = await _http.PostAsJsonAsync($"api/groups/{groupId}/respond", new { accept });
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> RemoveMemberAsync(Guid groupId, Guid memberId)
    {
        var response = await _http.DeleteAsync($"api/groups/{groupId}/members/{memberId}");
        return response.IsSuccessStatusCode;
    }

    public async Task<(bool Ok, string? Error)> AssignToGroupAsync(Guid subscriptionId, Guid groupId)
    {
        var response = await _http.PostAsJsonAsync($"api/subscriptions/{subscriptionId}/assign-group", new { groupId });
        if (response.IsSuccessStatusCode) return (true, null);
        return (false, await SafeReadError(response));
    }

    public async Task<bool> RemoveFromGroupAsync(Guid subscriptionId)
    {
        var response = await _http.DeleteAsync($"api/subscriptions/{subscriptionId}/assign-group");
        return response.IsSuccessStatusCode;
    }

    public async Task<(bool Ok, string? Error)> UpdateMemberSharesAsync(Guid subscriptionId, List<(Guid GroupMemberId, decimal Percentage)> shares)
    {
        var response = await _http.PutAsJsonAsync($"api/subscriptions/{subscriptionId}/member-shares", new
        {
            shares = shares.Select(s => new { groupMemberId = s.GroupMemberId, percentage = s.Percentage })
        });
        if (response.IsSuccessStatusCode) return (true, null);
        return (false, await SafeReadError(response));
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

    public async Task<(bool Ok, string? Error)> DeleteGroupAsync(Guid groupId)
    {
        var response = await _http.DeleteAsync($"api/groups/{groupId}");
        if (response.IsSuccessStatusCode) return (true, null);
        return (false, await SafeReadError(response));
    }

    private class CreateGroupResult { public Guid Id { get; set; } }
    private class ErrorDto { public string? Error { get; set; } }
}