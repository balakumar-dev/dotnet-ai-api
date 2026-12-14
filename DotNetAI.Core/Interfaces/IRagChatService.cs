using DotNetAI.Core.DTOs;

namespace DotNetAI.Core.Interfaces;

public interface IRagChatService
{
    Task<RagChatResponse> AskAsync(ChatRequest request, CancellationToken cancellationToken = default);
}
