using Microsoft.JSInterop;

namespace SubTrackerPro.Auth;

public class LanguageHttpHandler : DelegatingHandler
{
    private readonly IJSRuntime _js;
    public LanguageHttpHandler(IJSRuntime js) => _js = js;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var lang = await _js.InvokeAsync<string?>("localStorage.getItem", "stp_lang");
        request.Headers.AcceptLanguage.TryParseAdd(lang ?? "cs");
        return await base.SendAsync(request, cancellationToken);
    }
}