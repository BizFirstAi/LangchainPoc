namespace LangChainAgentApi.Models;

public class AgentRequest
{
    public string Text { get; set; } = string.Empty;
    public string? SystemPrompt { get; set; }
}

public class AgentResponse
{
    public string Response { get; set; } = string.Empty;
    public string InputText { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? Error { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

public class DocumentRequest
{
    public string Content { get; set; } = string.Empty;
    public string? Metadata { get; set; }
}

public class Document
{
    public int Id { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? Metadata { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class RagRequest
{
    public string Question { get; set; } = string.Empty;
    public int TopK { get; set; } = 3;
}

public class RagResponse
{
    public bool Success { get; set; }
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public List<Document> SourceDocuments { get; set; } = new();
    public string? Error { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}