using System.Net;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using SubTrackerPro.Server.Services;
using SubTrackerPro.Tests.TestSupport;
using Xunit;

namespace SubTrackerPro.Tests.Services;

public class ExchangeRateServiceTests
{
    private static ExchangeRateService CreateService(FakeHttpMessageHandler handler, out IMemoryCache cache)
    {
        cache = new MemoryCache(new MemoryCacheOptions());
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.frankfurter.dev") };
        return new ExchangeRateService(httpClient, cache);
    }

    [Fact]
    public async Task GetRatesAsync_NoSymbolsAfterFilteringBase_ReturnsEmptyWithoutHttpCall()
    {
        var handler = new FakeHttpMessageHandler(_ => throw new InvalidOperationException("should not be called"));
        var service = CreateService(handler, out _);

        var result = await service.GetRatesAsync("CZK", new[] { "CZK" });

        Assert.Empty(result);
        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public async Task GetRatesAsync_SuccessfulResponse_ReturnsRates()
    {
        var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"amount":1,"base":"CZK","date":"2026-07-12","rates":{"USD":0.043,"EUR":0.040}}""",
                Encoding.UTF8, "application/json")
        });
        var service = CreateService(handler, out _);

        var result = await service.GetRatesAsync("CZK", new[] { "USD", "EUR" });

        Assert.Equal(0.043m, result["USD"]);
        Assert.Equal(0.040m, result["EUR"]);
    }

    [Fact]
    public async Task GetRatesAsync_CachesResultAcrossCalls()
    {
        var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"amount":1,"base":"CZK","date":"2026-07-12","rates":{"USD":0.043}}""",
                Encoding.UTF8, "application/json")
        });
        var service = CreateService(handler, out _);

        await service.GetRatesAsync("CZK", new[] { "USD" });
        await service.GetRatesAsync("CZK", new[] { "USD" });

        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task GetRatesAsync_HttpFailure_ReturnsEmptyDictionaryInsteadOfThrowing()
    {
        var handler = new FakeHttpMessageHandler(_ => throw new HttpRequestException("network down"));
        var service = CreateService(handler, out _);

        var result = await service.GetRatesAsync("CZK", new[] { "USD" });

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetRatesAsync_DuplicateSymbolsAreDeduplicated()
    {
        HttpRequestMessage? capturedRequest = null;
        var handler = new FakeHttpMessageHandler(req =>
        {
            capturedRequest = req;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"amount":1,"base":"CZK","date":"2026-07-12","rates":{"USD":0.043}}""",
                    Encoding.UTF8, "application/json")
            };
        });
        var service = CreateService(handler, out _);

        await service.GetRatesAsync("CZK", new[] { "USD", "USD", "USD" });

        Assert.NotNull(capturedRequest);
        Assert.DoesNotContain("USD,USD", capturedRequest!.RequestUri!.ToString());
    }
}
