using System.Text.Json;
using System.Web;
using LangChainAgentApi.Models;

namespace LangChainAgentApi.Services;

public class WeatherService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<WeatherService> _logger;

    public WeatherService(HttpClient httpClient, ILogger<WeatherService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<WeatherResponse> GetWeatherAsync(string city)
    {
        try
        {
            // Step 1 — geocode city to lat/lon (free, no key)
            var encodedCity = HttpUtility.UrlEncode(city);
            var geoUrl = $"https://geocoding-api.open-meteo.com/v1/search?name={encodedCity}&count=1&language=en&format=json";
            var geoJson = await _httpClient.GetStringAsync(geoUrl);

            using var geoDoc = JsonDocument.Parse(geoJson);
            var results = geoDoc.RootElement.GetProperty("results");
            var first   = results[0];

            var lat  = first.GetProperty("latitude").GetDouble();
            var lon  = first.GetProperty("longitude").GetDouble();
            var name = first.GetProperty("name").GetString() ?? city;

            // Step 2 — get weather for lat/lon (free, no key)
            var weatherUrl = $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}" +
                             $"&current_weather=true&hourly=weathercode";
            var weatherJson = await _httpClient.GetStringAsync(weatherUrl);

            using var weatherDoc = JsonDocument.Parse(weatherJson);
            var current = weatherDoc.RootElement.GetProperty("current_weather");

            var temp      = current.GetProperty("temperature").GetDouble();
            var windspeed = current.GetProperty("windspeed").GetDouble();
            var code      = current.GetProperty("weathercode").GetInt32();

            return new WeatherResponse
            {
                City        = name,
                Temperature = temp,
                WindSpeed   = windspeed,
                Description = GetWeatherDescription(code)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Weather fetch failed for city: {City}", city);
            return new WeatherResponse
            {
                City        = city,
                Temperature = 0,
                WindSpeed   = 0,
                Description = $"Error: {ex.Message}"
            };
        }
    }

    private static string GetWeatherDescription(int code) => code switch
    {
        0          => "Clear sky",
        1 or 2 or 3 => "Partly cloudy",
        45 or 48   => "Foggy",
        51 or 53 or 55 => "Drizzle",
        61 or 63 or 65 => "Rain",
        71 or 73 or 75 => "Snow",
        80 or 81 or 82 => "Rain showers",
        95         => "Thunderstorm",
        _          => "Unknown"
    };
}