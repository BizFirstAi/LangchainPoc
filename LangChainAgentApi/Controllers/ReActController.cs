using Microsoft.AspNetCore.Mvc;
using LangChainAgentApi.Models;
using LangChainAgentApi.Services;

namespace LangChainAgentApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReActController : ControllerBase
{
    private readonly ReActAgentService    _sequential;
    private readonly ParallelAgentService _parallel;

    public ReActController(ReActAgentService sequential, ParallelAgentService parallel)
    {
        _sequential = sequential;
        _parallel   = parallel;
    }

    /// <summary>
    /// ReAct Multi-Agent — SEQUENTIAL mode (agents run one at a time)
    /// RAG Agent → Search Agent → Weather Agent → Orchestrator synthesizes
    /// </summary>
    [HttpPost("run")]
    public async Task<IActionResult> RunSequential(
        [FromBody] ReActRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
            return BadRequest("Question is required.");

        var result = await _sequential.RunSequentialAsync(request, ct);
        return result.Success ? Ok(result) : StatusCode(500, result);
    }

    /// <summary>
    /// ReAct Multi-Agent — PARALLEL mode (all agents run simultaneously)
    /// RAG + Search + Weather all run at once → Orchestrator synthesizes
    /// </summary>
    [HttpPost("run-parallel")]
    public async Task<IActionResult> RunParallel(
        [FromBody] ReActRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
            return BadRequest("Question is required.");

        var result = await _parallel.RunParallelAsync(request, ct);
        return result.Success ? Ok(result) : StatusCode(500, result);
    }
}