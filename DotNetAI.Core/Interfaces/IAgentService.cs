using DotNetAI.Core.DTOs;

namespace DotNetAI.Core.Interfaces;

public interface IAgentService
{
    Task<AgentResponse> RunAsync(AgentRequest request, CancellationToken cancellationToken = default);
}
