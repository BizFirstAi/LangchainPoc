using LangChainAgentApi.Models;

namespace LangChainAgentApi.Services;

/// <summary>
/// Contract for the AI agent service.
/// Swap out the implementation (LangChain, other agents, etc.) without touching the controller.
/// </summary>
public interface IAgentService
{
    Task<AgentResponse> RunAsync(AgentRequest request, CancellationToken cancellationToken = default);
}
