namespace LangChainAgentApi.Models;

// ── MCP Tool Models ──────────────────────────────────────────

public class SearchResult
{
    public string Title    { get; set; } = string.Empty;
    public string Snippet  { get; set; } = string.Empty;
    public string Url      { get; set; } = string.Empty;
}

public class SearchResponse
{
    public string        Query   { get; set; } = string.Empty;
    public List<SearchResult> Results { get; set; } = new();
}

public class WeatherResponse
{
    public string City        { get; set; } = string.Empty;
    public double Temperature { get; set; }
    public double WindSpeed   { get; set; }
    public string Description { get; set; } = string.Empty;
}

// ── ReAct Agent Models ───────────────────────────────────────

public class ReActRequest
{
    public string Question    { get; set; } = string.Empty;
    public string? City       { get; set; }   // optional, for weather tool
    public bool   UseRag      { get; set; } = true;
    public bool   UseSearch   { get; set; } = true;
    public bool   UseWeather  { get; set; } = false;
}

public class AgentStep
{
    public string AgentName   { get; set; } = string.Empty;
    public string Thought     { get; set; } = string.Empty;
    public string Action      { get; set; } = string.Empty;
    public string Observation { get; set; } = string.Empty;
}

public class ReActResponse
{
    public bool             Success      { get; set; }
    public string           Question     { get; set; } = string.Empty;
    public string           FinalAnswer  { get; set; } = string.Empty;
    public List<AgentStep>  Steps        { get; set; } = new();
    public string           Mode         { get; set; } = string.Empty; // "sequential" or "parallel"
    public long             ElapsedMs    { get; set; }
    public string?          Error        { get; set; }
}