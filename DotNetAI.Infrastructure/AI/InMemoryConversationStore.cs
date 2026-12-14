using System.Collections.Concurrent;
using DotNetAI.Core.DTOs;
using DotNetAI.Core.Interfaces;

namespace DotNetAI.Infrastructure.AI;

public sealed class InMemoryConversationStore : IConversationStore
{
    private readonly ConcurrentDictionary<string, List<ConversationTurn>> _sessions = new();

    public IReadOnlyList<ConversationTurn> GetHistory(string sessionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        return _sessions.TryGetValue(sessionId, out List<ConversationTurn>? turns)
            ? turns.AsReadOnly()
            : [];
    }

    public void AppendTurn(string sessionId, ConversationTurn turn)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentNullException.ThrowIfNull(turn);

        List<ConversationTurn> turns = _sessions.GetOrAdd(sessionId, _ => []);
        lock (turns)
        {
            turns.Add(turn);
        }
    }

    public bool DeleteSession(string sessionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        return _sessions.TryRemove(sessionId, out _);
    }
}
