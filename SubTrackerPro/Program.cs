using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using SubTrackerPro;
using SubTrackerPro.Auth;
using SubTrackerPro.Resources;
using SubTrackerPro.Services;
using System.Globalization;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// API base URL – configure in wwwroot/appsettings.json
var apiUrl = builder.Configuration["ApiBaseUrl"]
    ?? throw new InvalidOperationException("ApiBaseUrl is not set in wwwroot/appsettings.json");

// ── JWT handler (adds Bearer token to every request) ───────
builder.Services.AddTransient<JwtHttpHandler>();
builder.Services.AddTransient<LanguageHttpHandler>();

builder.Services.AddHttpClient("API", client =>
    client.BaseAddress = new Uri(apiUrl.TrimEnd('/') + "/"))
    .AddHttpMessageHandler<LanguageHttpHandler>()
    .AddHttpMessageHandler<JwtHttpHandler>();

builder.Services.AddHttpClient("Auth", client =>
    client.BaseAddress = new Uri(apiUrl.TrimEnd('/') + "/"))
    .AddHttpMessageHandler<LanguageHttpHandler>();

// ── App services ───────────────────────────────────────────
builder.Services.AddScoped<AuthService>(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    var js = sp.GetRequiredService<IJSRuntime>();
    var loc = sp.GetRequiredService<IStringLocalizer<SharedResources>>();
    return new AuthService(factory.CreateClient("Auth"), js, loc);
});
builder.Services.AddScoped<SubscriptionService>(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    return new SubscriptionService(factory.CreateClient("API"));
});

builder.Services.AddScoped<CurrencyState>();

builder.Services.AddScoped<CurrencyService>(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    return new CurrencyService(factory.CreateClient("API"));
});

builder.Services.AddScoped<SharingService>(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    var loc = sp.GetRequiredService<IStringLocalizer<SharedResources>>();
    return new SharingService(factory.CreateClient("API"), loc);
});

builder.Services.AddScoped<GroupService>(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    var loc = sp.GetRequiredService<IStringLocalizer<SharedResources>>();
    return new GroupService(factory.CreateClient("API"), loc);
});

builder.Services.AddScoped<NotificationService>();

// ── Auth state ─────────────────────────────────────────────
builder.Services.AddOptions();
builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<CustomAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(
    p => p.GetRequiredService<CustomAuthStateProvider>());


builder.Services.AddLocalization();

var host = builder.Build();

// ── Nastavení kultury podle uložené volby ───────────────────
var jsRuntime = host.Services.GetRequiredService<IJSRuntime>();
var savedLang = await jsRuntime.InvokeAsync<string?>("localStorage.getItem", "stp_lang");

var culture = new CultureInfo(savedLang ?? "cs");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

await host.RunAsync();
