using DotNetAI.Core.DTOs;

namespace DotNetAI.Core.Interfaces;

public interface IConversationStore
{
    IReadOnlyList<ConversationTurn> GetHistory(string sessionId);

    void AppendTurn(string sessionId, ConversationTurn turn);

    bool DeleteSession(string sessionId);
}
