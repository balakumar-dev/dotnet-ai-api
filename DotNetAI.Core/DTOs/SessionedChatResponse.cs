namespace DotNetAI.Core.DTOs;

public sealed class SessionedChatResponse
{
    public string Response { get; set; } = string.Empty;

    public string SessionId { get; set; } = string.Empty;
}
