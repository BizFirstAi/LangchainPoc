namespace LangChainAgentApi.Models;

/// <summary>
/// Incoming request payload for the AI agent.
/// </summary>
public class AgentRequest
{
    /// <summary>
    /// The text/prompt you want the AI agent to process.
    /// </summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Optional: Override the system prompt for this specific request.
    /// If empty, the default system prompt from appsettings is used.
    /// </summary>
    public string? SystemPrompt { get; set; }
}

/// <summary>
/// Response payload returned by the AI agent.
/// </summary>
public class AgentResponse
{
    /// <summary>
    /// The AI-generated response text.
    /// </summary>
    public string Response { get; set; } = string.Empty;

    /// <summary>
    /// The original input text that was sent.
    /// </summary>
    public string InputText { get; set; } = string.Empty;

    /// <summary>
    /// Indicates whether the call succeeded.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Error message if Success is false, null otherwise.
    /// </summary>
    public string? Error { get; set; }

    /// <summary>
    /// Timestamp of the response (UTC).
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
