using DotNetAI.Core.DTOs;
using DotNetAI.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace DotNetAI.Infrastructure.AI;

public sealed class ConversationChatService : IConversationChatService
{
    private readonly IAIService _aiService;
    private readonly IConversationStore _store;
    private readonly ILogger<ConversationChatService> _logger;

    public ConversationChatService(
        IAIService aiService,
        IConversationStore store,
        ILogger<ConversationChatService> logger)
    {
        _aiService = aiService;
        _store = store;
        _logger = logger;
    }

    public async Task<SessionedChatResponse> ChatAsync(
        SessionedChatRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Message))
        {
            throw new ArgumentException("Message cannot be empty.", nameof(request));
        }

        string sessionId = string.IsNullOrWhiteSpace(request.SessionId)
            ? Guid.NewGuid().ToString("N")
            : request.SessionId;

        IReadOnlyList<ConversationTurn> history = _store.GetHistory(sessionId);

        _logger.LogInformation(
            "Session {SessionId}: sending message with {TurnCount} prior turns.",
            sessionId, history.Count);

        ChatResponse result = await _aiService.ChatWithHistoryAsync(history, request.Message, cancellationToken);

        _store.AppendTurn(sessionId, new ConversationTurn { Role = "user",  Content = request.Message });
        _store.AppendTurn(sessionId, new ConversationTurn { Role = "model", Content = result.Response });

        return new SessionedChatResponse
        {
            Response = result.Response,
            SessionId = sessionId
        };
    }
}
