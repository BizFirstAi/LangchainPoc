using Microsoft.AspNetCore.Mvc;
using LangChainAgentApi.Models;
using LangChainAgentApi.Services;

namespace LangChainAgentApi.Controllers;

/// <summary>
/// AI Agent endpoint — accepts text, returns an AI-generated response.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AgentController : ControllerBase
{
    private readonly IAgentService _agentService;
    private readonly ILogger<AgentController> _logger;

    public AgentController(IAgentService agentService, ILogger<AgentController> logger)
    {
        _agentService = agentService;
        _logger       = logger;
    }

    /// <summary>
    /// Send a text prompt to the AI agent and receive a response.
    /// </summary>
    /// <param name="request">The input text (and optional system prompt override).</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>AI-generated response.</returns>
    /// <response code="200">Agent responded successfully.</response>
    /// <response code="400">Input validation failed.</response>
    /// <response code="500">Agent or provider error.</response>
    [HttpPost("chat")]
    [ProducesResponseType(typeof(AgentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(AgentResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(AgentResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Chat(
        [FromBody] AgentRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
        {
            return BadRequest(new AgentResponse
            {
                Success   = false,
                InputText = request.Text,
                Error     = "Field 'text' is required and cannot be empty.",
            });
        }

        _logger.LogInformation("POST /api/agent/chat — text length={Length}", request.Text.Length);

        var result = await _agentService.RunAsync(request, cancellationToken);

        if (!result.Success)
        {
            // Distinguish user errors (bad input) from internal failures
            return StatusCode(StatusCodes.Status500InternalServerError, result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Health check — confirms the API is running.
    /// </summary>
    [HttpGet("health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Health() =>
        Ok(new { status = "healthy", utc = DateTime.UtcNow });
}
