using Microsoft.JSInterop;
using System.Net;
using System.Net.Http.Json;

namespace SubTrackerPro.Auth;

public class JwtHttpHandler : DelegatingHandler
{
    private readonly IJSRuntime _js;
    private readonly IHttpClientFactory _factory;

    public JwtHttpHandler(IJSRuntime js, IHttpClientFactory factory)
    {
        _js = js;
        _factory = factory;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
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

                        // Zopakuj původní request s novým tokenem
                        var retryRequest = await CloneRequestAsync(request);
                        retryRequest.Headers.Authorization = new("Bearer", result.Token);
                        response = await base.SendAsync(retryRequest, cancellationToken);
                    }
                }
                else
                {
                    // Refresh token je taky neplatný – uživatel musí zpět na login
                    await _js.InvokeVoidAsync("localStorage.removeItem", "stp_token");
                    await _js.InvokeVoidAsync("localStorage.removeItem", "stp_refresh_token");
                    await _js.InvokeVoidAsync("localStorage.removeItem", "stp_session");
                }
            }
        }

        return response;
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