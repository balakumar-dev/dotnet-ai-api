using DotNetAI.Core.DTOs;

namespace DotNetAI.Core.Interfaces;

public interface IConversationChatService
{
    Task<SessionedChatResponse> ChatAsync(SessionedChatRequest request, CancellationToken cancellationToken = default);
}
