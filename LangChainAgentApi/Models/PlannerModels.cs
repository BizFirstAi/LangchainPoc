namespace LangChainAgentApi.Models;

public class PlannerRequest
{
    public string Question { get; set; } = "";
}

public class PlannerStepResult
{
    public string ToolName { get; set; } = "";
    public string Result { get; set; } = "";
}

public class PlannerResponse
{
    public bool Success { get; set; }
    public string Question { get; set; } = "";
    public List<string> Plan { get; set; } = new();
    public List<PlannerStepResult> ToolResults { get; set; } = new();
    public string FinalAnswer { get; set; } = "";
    public long ElapsedMs { get; set; }
}