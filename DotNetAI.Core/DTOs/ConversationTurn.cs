namespace DotNetAI.Core.DTOs;

public sealed class ConversationTurn
{
    /// <summary>Role values: "user" or "model".</summary>
    public string Role { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;
}
