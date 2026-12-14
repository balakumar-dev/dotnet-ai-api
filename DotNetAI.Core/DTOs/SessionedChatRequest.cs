namespace DotNetAI.Core.DTOs;

public sealed class SessionedChatRequest
{
    public string Message { get; set; } = string.Empty;

    /// <summary>Null on first turn; returned SessionId from prior response on subsequent turns.</summary>
    public string? SessionId { get; set; }
}
