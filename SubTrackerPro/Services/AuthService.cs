using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using SubTrackerPro.Models;
using SubTrackerPro.Resources;
using System.Net.Http.Json;
using System.Text.Json;

namespace SubTrackerPro.Services;

public class AuthService
{
    private readonly HttpClient _http;
    private readonly IJSRuntime _js;
    private readonly IStringLocalizer<SharedResources> _loc;
    private const string TokenKey = "stp_token";
    private const string SessionKey = "stp_session";
    private const string RefreshTokenKey = "stp_refresh_token";

    private UserSession? _session;
    private bool _loaded;

    public AuthService(HttpClient http, IJSRuntime js, IStringLocalizer<SharedResources> loc)
    {
        _http = http;
        _js = js;
        _loc = loc;
    }

    public async Task<UserSession?> GetSessionAsync()
    {
        if (_loaded) return _session?.IsValid == true ? _session : null;
        try
        {
            var json = await _js.InvokeAsync<string?>("localStorage.getItem", SessionKey);
            if (!string.IsNullOrEmpty(json))
            {
                _session = JsonSerializer.Deserialize<UserSession>(json);
                if (_session?.IsValid != true) _session = null;
            }
        }
        catch { _session = null; }
        _loaded = true;
        return _session;
    }

    public async Task<(bool Ok, bool RequiresTwoFactor, string? TwoFactorToken, string? Error)> LoginAsync(string email, string password)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/login",
                new { email = email.Trim(), password });

            if (!response.IsSuccessStatusCode)
            {
                var err = await SafeReadError(response);
                return (false, false, null, err);
            }

            var raw = await response.Content.ReadFromJsonAsync<JsonElement>();

            if (raw.TryGetProperty("requiresTwoFactor", out var rtf) && rtf.GetBoolean())
            {
                var token = raw.GetProperty("twoFactorToken").GetString();
                return (false, true, token, null);
            }

            var result = raw.Deserialize<ApiAuthResponse>(new JsonSerializerOptions(JsonSerializerDefaults.Web));
            if (result is null) return (false, false, null, _loc["UnexpectedServerResponse"]);

            await PersistSessionAsync(result);
            return (true, false, null, null);
        }
        catch (HttpRequestException)
        {
            return (false, false, null, _loc["CannotConnectToServer"]);
        }
    }

    public async Task<(bool Ok, string? Error)> VerifyTwoFactorAsync(string twoFactorToken, string code, bool isRecoveryCode)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/verify-2fa",
                new { twoFactorToken, code, isRecoveryCode });

            if (!response.IsSuccessStatusCode)
            {
                var err = await SafeReadError(response);
                return (false, err);
            }

            var result = await response.Content.ReadFromJsonAsync<ApiAuthResponse>();
            if (result is null) return (false, _loc["UnexpectedServerResponse"]);

            await PersistSessionAsync(result);
            return (true, null);
        }
        catch (HttpRequestException)
        {
            return (false, _loc["CannotConnectToServer"]);
        }
    }

    public async Task<(bool Ok, string? Error)> RegisterAsync(string username, string email, string password, bool acceptedTerms)
    {
        if (password.Length < 6) return (false, _loc["PasswordTooShort"]);
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/register",
                new { username = username.Trim(), email = email.Trim(), password, acceptedTerms });

            if (!response.IsSuccessStatusCode)
            {
                var err = await SafeReadError(response);
                return (false, err);
            }

            var result = await response.Content.ReadFromJsonAsync<ApiAuthResponse>();
            if (result is null) return (false, _loc["UnexpectedServerResponse"]);

            await PersistSessionAsync(result);
            return (true, null);
        }
        catch (HttpRequestException)
        {
            return (false, _loc["CannotConnectToServer"]);
        }
    }

    public async Task LogoutAsync()
    {
        var refreshToken = await _js.InvokeAsync<string?>("localStorage.getItem", RefreshTokenKey);
        if (!string.IsNullOrEmpty(refreshToken))
        {
            try { await _http.PostAsJsonAsync("api/auth/logout", new { refreshToken }); } catch { }
        }

        _session = null;
        _loaded = false;
        await _js.InvokeVoidAsync("localStorage.removeItem", TokenKey);
        await _js.InvokeVoidAsync("localStorage.removeItem", RefreshTokenKey);
        await _js.InvokeVoidAsync("localStorage.removeItem", SessionKey);
    }

    private async Task PersistSessionAsync(ApiAuthResponse result)
    {
        _session = new UserSession
        {
            UserId = result.UserId,
            Username = result.Username,
            Email = result.Email,
            Plan = result.Plan,
            EmailConfirmed = result.EmailConfirmed,
            IsAdmin = result.IsAdmin,
            ExpiresAt = DateTime.UtcNow.AddDays(30)
        };
        _loaded = true;
        await _js.InvokeVoidAsync("localStorage.setItem", TokenKey, result.Token);
        await _js.InvokeVoidAsync("localStorage.setItem", RefreshTokenKey, result.RefreshToken);
        await _js.InvokeVoidAsync("localStorage.setItem", SessionKey,
            JsonSerializer.Serialize(_session));
    }

    private async Task<string> SafeReadError(HttpResponseMessage response)
    {
        try
        {
            var err = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
            return err?.Error ?? string.Format(_loc["ErrorWithCode"], (int)response.StatusCode);
        }
        catch
        {
            return string.Format(_loc["ErrorWithCode"], (int)response.StatusCode);
        }
    }

    public async Task<(bool Ok, string? Error)> ConfirmEmailAsync(string email, string token)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/confirm-email",
                new { email, token });

            if (!response.IsSuccessStatusCode)
            {
                var err = await SafeReadError(response);
                return (false, err);
            }

            return (true, null);
        }
        catch (HttpRequestException)
        {
            return (false, _loc["CannotConnectToServer"]);
        }
    }

    public async Task<(bool Ok, string? Error)> ResetPasswordAsync(string email, string token, string newPassword)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/reset-password",
                new { email, token, newPassword });

            if (!response.IsSuccessStatusCode)
            {
                var err = await SafeReadError(response);
                return (false, err);
            }

            return (true, null);
        }
        catch (HttpRequestException)
        {
            return (false, _loc["CannotConnectToServer"]);
        }
    }

    public async Task<(bool Ok, string? Error)> ResendConfirmationAsync()
    {
        var session = await GetSessionAsync();
        if (session == null) return (false, _loc["NotSignedIn"]);

        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/resend-confirmation",
                new { email = session.Email });

            if (!response.IsSuccessStatusCode)
            {
                var err = await SafeReadError(response);
                return (false, err);
            }

            return (true, null);
        }
        catch (HttpRequestException)
        {
            return (false, _loc["CannotConnectToServerShort"]);
        }
    }

    public async Task PersistUpdatedSessionAsync(UserSession session)
    {
        _session = session;
        await _js.InvokeVoidAsync("localStorage.setItem", SessionKey, JsonSerializer.Serialize(_session));
    }

    public async Task<(bool Ok, string? Error)> ForgotPasswordAsync(string email)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/forgot-password", new { email });

            if (!response.IsSuccessStatusCode)
            {
                var err = await SafeReadError(response);
                return (false, err);
            }

            return (true, null);
        }
        catch (HttpRequestException)
        {
            return (false, _loc["CannotConnectToServerShort"]);
        }
    }
    public async Task<string?> GetRefreshTokenAsync()
    {
        return await _js.InvokeAsync<string?>("localStorage.getItem", RefreshTokenKey);
    }

    private class ApiAuthResponse
    {
        public string UserId { get; set; } = "";
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string Plan { get; set; } = "";
        public string Token { get; set; } = "";
        public string RefreshToken { get; set; } = "";
        public bool EmailConfirmed { get; set; }
        public bool IsAdmin { get; set; }
    }

    private class ApiMessageResponse
    {
        public string? Message { get; set; }
    }

    private class ApiErrorResponse
    {
        public string? Error { get; set; }
    }
}