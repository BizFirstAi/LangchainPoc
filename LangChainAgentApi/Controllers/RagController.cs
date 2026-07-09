using Microsoft.AspNetCore.Mvc;
using LangChainAgentApi.Models;
using LangChainAgentApi.Services;

namespace LangChainAgentApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class RagController : ControllerBase
{
    private readonly RagService _ragService;

    public RagController(RagService ragService)
    {
        _ragService = ragService;
    }

    [HttpPost("ask")]
    public async Task<IActionResult> Ask([FromBody] RagRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
            return BadRequest(new RagResponse { Success = false, Error = "Question is required." });

        var result = await _ragService.AskAsync(request, ct);
        return result.Success ? Ok(result) : StatusCode(500, result);
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string query, [FromQuery] int topK = 3)
    {
        if (string.IsNullOrWhiteSpace(query))
            return BadRequest("Query is required.");

        var docs = await _ragService.SearchDocumentsAsync(query, topK);
        return Ok(new { query, count = docs.Count, documents = docs });
    }

    [HttpPost("documents")]
    public async Task<IActionResult> AddDocument([FromBody] DocumentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
            return BadRequest("Content is required.");

        var doc = await _ragService.AddDocumentAsync(request);
        return Ok(doc);
    }

    [HttpGet("documents")]
    public async Task<IActionResult> GetDocuments()
    {
        var docs = await _ragService.GetAllDocumentsAsync();
        return Ok(new { count = docs.Count, documents = docs });
    }
}
