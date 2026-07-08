using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubTrackerPro.Server.Services;

namespace SubTrackerPro.Server.Controllers;

[ApiController]
[Route("api/exchange-rates")]
[Authorize]
public class ExchangeRatesController : ControllerBase
{
    private readonly IExchangeRateService _rates;

    public ExchangeRatesController(IExchangeRateService rates) => _rates = rates;

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string baseCurrency, [FromQuery] string symbols)
    {
        if (string.IsNullOrWhiteSpace(baseCurrency))
            return BadRequest();

        var symbolList = (symbols ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var rates = await _rates.GetRatesAsync(baseCurrency.ToUpper(), symbolList.Select(s => s.ToUpper()));
        return Ok(rates);
    }
}