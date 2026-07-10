using LangChainAgentApi.Models;

namespace LangChainAgentApi.Services;

public class PlannerExecutorService
{
    private readonly DuckDuckGoService _search;
    private readonly WeatherService _weather;
    private readonly RagService _rag;

    public PlannerExecutorService(
        DuckDuckGoService search,
        WeatherService weather,
        RagService rag)
    {
        _search = search;
        _weather = weather;
        _rag = rag;
    }

    public async Task<List<PlannerStepResult>> ExecutePlanAsync(string question, List<string> plan)
    {
        var tasks = new List<Task<PlannerStepResult>>();
        foreach (var tool in plan)
            tasks.Add(ExecuteToolAsync(tool, question));
        var results = await Task.WhenAll(tasks);
        return results.ToList();
    }

    private async Task<PlannerStepResult> ExecuteToolAsync(string tool, string question)
    {
        switch (tool.ToLower())
        {
            case "search":
    var searchResponse = await _search.SearchAsync(question);
    var searchText = string.Join("\n", searchResponse.Results.Select(r => $"{r.Title}: {r.Snippet}"));
    return new PlannerStepResult { ToolName = "search", Result = searchText };

            case "weather":
                var city = ExtractCity(question);
                var weather = await _weather.GetWeatherAsync(city);
                return new PlannerStepResult
                {
                    ToolName = "weather",
                    Result = $"Weather in {weather.City}: {weather.Temperature}°C, {weather.Description}, Wind: {weather.WindSpeed} km/h"
                };

            case "rag":
                var ragRequest = new RagRequest { Question = question };
                var ragResponse = await _rag.AskAsync(ragRequest);
                return new PlannerStepResult
                {
                    ToolName = "rag",
                    Result = ragResponse.Success ? ragResponse.Answer : "RAG found no relevant documents."
                };

            case "sql":
                return new PlannerStepResult
                {
                    ToolName = "sql",
                    Result = "SQL Agent: [Mock] Query executed. Found 42 records matching the request."
                };

            case "email":
                return new PlannerStepResult
                {
                    ToolName = "email",
                    Result = "Email Agent: [Mock] Inbox checked. 3 unread emails found. No emails matching this query."
                };

            case "calendar":
                return new PlannerStepResult
                {
                    ToolName = "calendar",
                    Result = "Calendar Agent: [Mock] Next meeting is tomorrow at 10:00 AM — Project Sync with PM."
                };

            default:
                return new PlannerStepResult { ToolName = tool, Result = "Tool not recognized." };
        }
    }

    private string ExtractCity(string question)
    {
        var cities = new[] { "Delhi", "Mumbai", "Bangalore", "Chennai", "Kolkata", "Hyderabad", "London", "New York", "Tokyo" };
        foreach (var city in cities)
        {
            if (question.Contains(city, StringComparison.OrdinalIgnoreCase))
                return city;
        }
        return "Delhi";
    }
}