using System.Diagnostics;
using System.Text;
using System.Text.Json;
using LangChainAgentApi.Models;

namespace LangChainAgentApi.Services;

public class ParallelAgentService
{
    private readonly ILogger<ParallelAgentService> _logger;
    private readonly IConfiguration                _configuration;
    private readonly HttpClient                    _httpClient;
    private readonly RagService                    _ragService;
    private readonly DuckDuckGoService             _searchService;
    private readonly WeatherService                _weatherService;

    public ParallelAgentService(
        ILogger<ParallelAgentService> logger,
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        RagService ragService,
        DuckDuckGoService searchService,
        WeatherService weatherService)
    {
        _logger         = logger;
        _configuration  = configuration;
        _httpClient     = httpClientFactory.CreateClient();
        _ragService     = ragService;
        _searchService  = searchService;
        _weatherService = weatherService;
    }

    public async Task<ReActResponse> RunParallelAsync(ReActRequest request, CancellationToken ct = default)
    {
        var sw    = Stopwatch.StartNew();
        var steps = new List<AgentStep>();

        try
        {
            // ── Launch all agents at the same time ─────────────────────
            var tasks = new List<Task<AgentStep>>();

            if (request.UseRag)
                tasks.Add(RunRagAgentAsync(request.Question, ct));

            if (request.UseSearch)
                tasks.Add(RunSearchAgentAsync(request.Question, ct));

            if (request.UseWeather && !string.IsNullOrWhiteSpace(request.City))
                tasks.Add(RunWeatherAgentAsync(request.City, ct));

            // Wait for ALL agents to finish simultaneously
            var results = await Task.WhenAll(tasks);
            steps.AddRange(results);

            // ── Orchestrator synthesizes all results ───────────────────
            var finalAnswer = await SynthesizeAsync(request.Question, steps, ct);

            sw.Stop();
            return new ReActResponse
            {
                Success     = true,
                Question    = request.Question,
                FinalAnswer = finalAnswer,
                Steps       = steps,
                Mode        = "parallel",
                ElapsedMs   = sw.ElapsedMilliseconds
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ReAct parallel agent failed.");
            sw.Stop();
            return new ReActResponse
            {
                Success   = false,
                Question  = request.Question,
                Steps     = steps,
                Mode      = "parallel",
                ElapsedMs = sw.ElapsedMilliseconds,
                Error     = ex.Message
            };
        }
    }

    private async Task<AgentStep> RunRagAgentAsync(string question, CancellationToken ct)
    {
        var step = new AgentStep
        {
            AgentName = "RAG Agent",
            Thought   = $"Searching internal knowledge base for: {question}",
            Action    = "Search pgvector database with cosine similarity"
        };

        var ragResult    = await _ragService.AskAsync(new RagRequest { Question = question, TopK = 3 }, ct);
        step.Observation = ragResult.Success
            ? $"RAG Answer: {ragResult.Answer}"
            : $"RAG returned no results: {ragResult.Error}";

        return step;
    }

    private async Task<AgentStep> RunSearchAgentAsync(string question, CancellationToken ct)
    {
        var step = new AgentStep
        {
            AgentName = "Search Agent",
            Thought   = $"Searching web for current information about: {question}",
            Action    = "Call DuckDuckGo API"
        };

        var searchResult = await _searchService.SearchAsync(question, 3);
        var snippets     = string.Join(" | ", searchResult.Results.Select(r => r.Snippet));
        step.Observation = $"Web Search Results: {snippets}";

        return step;
    }

    private async Task<AgentStep> RunWeatherAgentAsync(string city, CancellationToken ct)
    {
        var step = new AgentStep
        {
            AgentName = "Weather Agent",
            Thought   = $"Fetching real-time weather for: {city}",
            Action    = "Call Open-Meteo API"
        };

        var weather      = await _weatherService.GetWeatherAsync(city);
        step.Observation = $"Weather in {weather.City}: {weather.Temperature}°C, " +
                           $"{weather.Description}, Wind: {weather.WindSpeed} km/h";

        return step;
    }

    private async Task<string> SynthesizeAsync(string question, List<AgentStep> steps, CancellationToken ct)
    {
        var ollamaBaseUrl = _configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";
        var chatModel     = _configuration["Ollama:ChatModel"] ?? "llama3.2";

        var context = new StringBuilder();
        context.AppendLine("You are an orchestrator AI. Based on the following observations from multiple agents running in parallel, provide a single clear and concise final answer.");
        context.AppendLine();
        foreach (var step in steps)
            context.AppendLine($"[{step.AgentName}] {step.Observation}");

        var payload = new
        {
            model    = chatModel,
            messages = new[]
            {
                new { role = "system", content = context.ToString() },
                new { role = "user",   content = $"Question: {question}\nProvide a final synthesized answer:" }
            },
            stream = false
        };

        var json     = JsonSerializer.Serialize(payload);
        var content  = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await _httpClient.PostAsync($"{ollamaBaseUrl}/api/chat", content, ct);
        var body     = await response.Content.ReadAsStringAsync(ct);

        using var doc = JsonDocument.Parse(body);
        return doc.RootElement
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? "(no answer)";
    }
}