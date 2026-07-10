using Microsoft.AspNetCore.Mvc;
using LangChainAgentApi.Models;
using LangChainAgentApi.Services;
using System.Text;
using System.Text.Json;
using System.Diagnostics;

namespace LangChainAgentApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlannerController : ControllerBase
{
    private readonly PlannerAgentService _planner;
    private readonly PlannerExecutorService _executor;
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public PlannerController(
        PlannerAgentService planner,
        PlannerExecutorService executor,
        HttpClient http,
        IConfiguration config)
    {
        _planner = planner;
        _executor = executor;
        _http = http;
        _config = config;
    }

    [HttpPost("run")]
    public async Task<IActionResult> Run([FromBody] PlannerRequest request)
    {
        var sw = Stopwatch.StartNew();

        // Step 1 — Planner decides which tools to use
        var plan = await _planner.CreatePlanAsync(request.Question);

        // Step 2 — Execute all tools in parallel
        var toolResults = await _executor.ExecutePlanAsync(request.Question, plan);

        // Step 3 — Synthesize final answer
        var finalAnswer = await SynthesizeAsync(request.Question, toolResults);

        sw.Stop();

        return Ok(new PlannerResponse
        {
            Success = true,
            Question = request.Question,
            Plan = plan,
            ToolResults = toolResults,
            FinalAnswer = finalAnswer,
            ElapsedMs = sw.ElapsedMilliseconds
        });
    }

    private async Task<string> SynthesizeAsync(string question, List<PlannerStepResult> results)
    {
        var baseUrl = _config["Ollama:BaseUrl"];
        var model = _config["Ollama:ChatModel"];

        var context = string.Join("\n\n", results.Select(r => $"[{r.ToolName.ToUpper()} AGENT]\n{r.Result}"));

        var prompt = $"""
            You are a helpful AI assistant. Using the results from multiple agents below, answer the user's question clearly and concisely.

            User Question: {question}

            Agent Results:
            {context}

            Provide a clear, complete final answer based on the above information.
            """;

        var payload = new { model, prompt, stream = false };
        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await _http.PostAsync($"{baseUrl}/api/generate", content);
        var body = await response.Content.ReadAsStringAsync();

        using var doc = JsonDocument.Parse(body);
        return doc.RootElement.GetProperty("response").GetString() ?? "No answer generated.";
    }
}