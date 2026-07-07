using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SubTrackerPro;
using SubTrackerPro.Auth;
using SubTrackerPro.Services;
using Microsoft.Extensions.DependencyInjection;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// API base URL – configure in wwwroot/appsettings.json
var apiUrl = builder.Configuration["ApiBaseUrl"]
    ?? throw new InvalidOperationException("ApiBaseUrl is not set in wwwroot/appsettings.json");

// ── JWT handler (adds Bearer token to every request) ───────
builder.Services.AddTransient<JwtHttpHandler>();

// ── HTTP client for the API (with JWT handler) ─────────────
builder.Services.AddHttpClient("API", client =>
    client.BaseAddress = new Uri(apiUrl.TrimEnd('/') + "/"))
    .AddHttpMessageHandler<JwtHttpHandler>();

// ── HTTP client without JWT (for auth endpoints) ───────────
builder.Services.AddHttpClient("Auth", client =>
    client.BaseAddress = new Uri(apiUrl.TrimEnd('/') + "/"));

// ── App services ───────────────────────────────────────────
builder.Services.AddScoped<AuthService>(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    var js      = sp.GetRequiredService<Microsoft.JSInterop.IJSRuntime>();
    return new AuthService(factory.CreateClient("Auth"), js);
});

builder.Services.AddScoped<SubscriptionService>(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    return new SubscriptionService(factory.CreateClient("API"));
});

builder.Services.AddScoped<NotificationService>();

// ── Auth state ─────────────────────────────────────────────
builder.Services.AddOptions();
builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<CustomAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(
    p => p.GetRequiredService<CustomAuthStateProvider>());

await builder.Build().RunAsync();
