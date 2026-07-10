using Microsoft.AspNetCore.Mvc;
using LangChainAgentApi.Services;

namespace LangChainAgentApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ToolsController : ControllerBase
{
    private readonly DuckDuckGoService _search;
    private readonly WeatherService    _weather;

    public ToolsController(DuckDuckGoService search, WeatherService weather)
    {
        _search  = search;
        _weather = weather;
    }

    /// <summary>Search the web using DuckDuckGo (free, no API key)</summary>
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string q, [FromQuery] int maxResults = 3)
    {
        if (string.IsNullOrWhiteSpace(q))
            return BadRequest("Query parameter 'q' is required.");

        var result = await _search.SearchAsync(q, maxResults);
        return Ok(result);
    }

    /// <summary>Get real weather data for any city (free, no API key)</summary>
    [HttpGet("weather")]
    public async Task<IActionResult> Weather([FromQuery] string city)
    {
        if (string.IsNullOrWhiteSpace(city))
            return BadRequest("Query parameter 'city' is required.");

        var result = await _weather.GetWeatherAsync(city);
        return Ok(result);
    }
}
