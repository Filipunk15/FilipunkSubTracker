using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Net;
using System.Net.Http.Json;

namespace SubTrackerPro.Auth;

public class JwtHttpHandler : DelegatingHandler
{
    private readonly IJSRuntime _js;
    private readonly IHttpClientFactory _factory;
    private readonly NavigationManager _nav;

    public JwtHttpHandler(IJSRuntime js, IHttpClientFactory factory, NavigationManager nav)
    {
        _js = js;
        _factory = factory;
        _nav = nav;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var lang = await _js.InvokeAsync<string?>("localStorage.getItem", "stp_lang");
        request.Headers.AcceptLanguage.TryParseAdd(lang ?? "cs");

        var token = await _js.InvokeAsync<string?>("localStorage.getItem", "stp_token");
        if (!string.IsNullOrEmpty(token))
            request.Headers.Authorization = new("Bearer", token);

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            var refreshToken = await _js.InvokeAsync<string?>("localStorage.getItem", "stp_refresh_token");
            if (!string.IsNullOrEmpty(refreshToken))
            {
                var authClient = _factory.CreateClient("Auth");
                var refreshResponse = await authClient.PostAsJsonAsync("api/auth/refresh", new { refreshToken });

                if (refreshResponse.IsSuccessStatusCode)
                {
                    var result = await refreshResponse.Content.ReadFromJsonAsync<RefreshResult>();
                    if (result != null)
                    {
                        await _js.InvokeVoidAsync("localStorage.setItem", "stp_token", result.Token);
                        await _js.InvokeVoidAsync("localStorage.setItem", "stp_refresh_token", result.RefreshToken);

                        var retryRequest = await CloneRequestAsync(request);
                        retryRequest.Headers.Authorization = new("Bearer", result.Token);
                        response = await base.SendAsync(retryRequest, cancellationToken);
                    }
                }
                else
                {
                    await ForceLogoutAsync();
                }
            }
            else
            {
                await ForceLogoutAsync();
            }
        }

        return response;
    }

    private async Task ForceLogoutAsync()
    {
        await _js.InvokeVoidAsync("localStorage.removeItem", "stp_token");
        await _js.InvokeVoidAsync("localStorage.removeItem", "stp_refresh_token");
        await _js.InvokeVoidAsync("localStorage.removeItem", "stp_session");
        _nav.NavigateTo("/login", forceLoad: true);
    }

    private static async Task<HttpRequestMessage> CloneRequestAsync(HttpRequestMessage original)
    {
        var clone = new HttpRequestMessage(original.Method, original.RequestUri);
        if (original.Content != null)
        {
            var contentBytes = await original.Content.ReadAsByteArrayAsync();
            clone.Content = new ByteArrayContent(contentBytes);
            foreach (var header in original.Content.Headers)
                clone.Content.Headers.Add(header.Key, header.Value);
        }
        foreach (var header in original.Headers)
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        return clone;
    }

    private class RefreshResult
    {
        public string Token { get; set; } = "";
        public string RefreshToken { get; set; } = "";
    }
}