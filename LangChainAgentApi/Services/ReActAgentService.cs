using System.Diagnostics;
using System.Text;
using System.Text.Json;
using LangChainAgentApi.Models;

namespace LangChainAgentApi.Services;

public class ReActAgentService
{
    private readonly ILogger<ReActAgentService> _logger;
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;
    private readonly RagService _ragService;
    private readonly DuckDuckGoService _searchService;
    private readonly WeatherService _weatherService;

    public ReActAgentService(ILogger<ReActAgentService> logger, IConfiguration configuration, IHttpClientFactory httpClientFactory, RagService ragService, DuckDuckGoService searchService, WeatherService weatherService)
    {
        _logger = logger;
        _configuration = configuration;
        _httpClient = httpClientFactory.CreateClient();
        _ragService = ragService;
        _searchService = searchService;
        _weatherService = weatherService;
    }

    public async Task<ReActResponse> RunSequentialAsync(ReActRequest request, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var steps = new List<AgentStep>();
        try
        {
            if (request.UseRag)
            {
                var step = new AgentStep { AgentName = "RAG Agent", Thought = "Searching internal knowledge base for: " + request.Question, Action = "Search pgvector database" };
                var ragResult = await _ragService.AskAsync(new RagRequest { Question = request.Question, TopK = 3 }, ct);
                step.Observation = ragResult.Success ? "RAG Answer: " + ragResult.Answer : "RAG error: " + ragResult.Error;
                steps.Add(step);
            }
            if (request.UseSearch)
            {
                var step = new AgentStep { AgentName = "Search Agent", Thought = "Searching web for: " + request.Question, Action = "Call DuckDuckGo API" };
                var searchResult = await _searchService.SearchAsync(request.Question, 3);
                var snippets = string.Join(" | ", searchResult.Results.Select(r => r.Snippet));
                step.Observation = "Web Results: " + snippets;
                steps.Add(step);
            }
            if (request.UseWeather && !string.IsNullOrWhiteSpace(request.City))
            {
                var step = new AgentStep { AgentName = "Weather Agent", Thought = "Fetching weather for: " + request.City, Action = "Call Open-Meteo API" };
                var weather = await _weatherService.GetWeatherAsync(request.City);
                step.Observation = "Weather in " + weather.City + ": " + weather.Temperature + "C, " + weather.Description + ", Wind: " + weather.WindSpeed + " km/h";
                steps.Add(step);
            }
            var finalAnswer = await SynthesizeAsync(request.Question, steps, ct);
            sw.Stop();
            return new ReActResponse { Success = true, Question = request.Question, FinalAnswer = finalAnswer, Steps = steps, Mode = "sequential", ElapsedMs = sw.ElapsedMilliseconds };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ReAct sequential agent failed.");
            sw.Stop();
            return new ReActResponse { Success = false, Question = request.Question, Steps = steps, Mode = "sequential", ElapsedMs = sw.ElapsedMilliseconds, Error = ex.Message };
        }
    }

    private async Task<string> SynthesizeAsync(string question, List<AgentStep> steps, CancellationToken ct)
    {
        var ollamaBaseUrl = _configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";
        var chatModel = _configuration["Ollama:ChatModel"] ?? "llama3.2";
        var context = new StringBuilder();
        context.AppendLine("You are an orchestrator AI. Provide a clear final answer based on agent observations.");
        foreach (var step in steps)
            context.AppendLine("[" + step.AgentName + "] " + step.Observation);
        var payload = new { model = chatModel, messages = new[] { new { role = "system", content = context.ToString() }, new { role = "user", content = "Question: " + question + " Give a final answer." } }, stream = false };
        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await _httpClient.PostAsync(ollamaBaseUrl + "/api/chat", content, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(body);
        return doc.RootElement.GetProperty("message").GetProperty("content").GetString() ?? "(no answer)";
    }
}
