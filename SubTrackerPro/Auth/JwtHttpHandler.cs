using Microsoft.JSInterop;

namespace SubTrackerPro.Auth;

public class JwtHttpHandler : DelegatingHandler
{
    private readonly IJSRuntime _js;
    public JwtHttpHandler(IJSRuntime js) => _js = js;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            var token = await _js.InvokeAsync<string?>(
                "localStorage.getItem", "stp_token");

            if (!string.IsNullOrEmpty(token))
                request.Headers.Authorization = new("Bearer", token);
        }
        catch { }

        return await base.SendAsync(request, cancellationToken);
    }
}
