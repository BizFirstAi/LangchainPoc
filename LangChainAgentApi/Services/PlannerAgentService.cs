using System.Text;
using System.Text.Json;

namespace LangChainAgentApi.Services;

public class PlannerAgentService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public PlannerAgentService(HttpClient http, IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    public async Task<List<string>> CreatePlanAsync(string question)
    {
        var baseUrl = _config["Ollama:BaseUrl"];
        var model = _config["Ollama:ChatModel"];

        var prompt = $"""
            You are a planner agent. Given a user question, decide which tools are needed to answer it.
            
            Available tools:
            - search: Use for current events, news, facts from the web
            - weather: Use when question mentions weather, temperature, forecast of any city
            - rag: Use for internal company knowledge, documents, BizFirstAI info
            - sql: Use when question asks about data, numbers, records, database queries
            - email: Use when question involves sending or reading emails
            - calendar: Use when question involves schedule, meetings, appointments, calendar

            User question: {question}

            Respond with ONLY a JSON array of tool names you need. Example: ["search", "weather"]
            Do not explain. Do not add any text. Just the JSON array.
            """;

        var payload = new
        {
            model,
            prompt,
            stream = false
        };

        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await _http.PostAsync($"{baseUrl}/api/generate", content);
        var body = await response.Content.ReadAsStringAsync();

        using var doc = JsonDocument.Parse(body);
        var raw = doc.RootElement.GetProperty("response").GetString() ?? "[]";

        // Clean up response and parse
        raw = raw.Trim();
        if (raw.Contains("["))
        {
            raw = raw[raw.IndexOf('[')..(raw.LastIndexOf(']') + 1)];
        }

        try
        {
            var tools = JsonSerializer.Deserialize<List<string>>(raw) ?? new List<string>();
            return tools;
        }
        catch
        {
            return new List<string> { "search" };
        }
    }
}