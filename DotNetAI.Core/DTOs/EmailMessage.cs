namespace DotNetAI.Core.DTOs;

public sealed class EmailMessage
{
    public string MessageId { get; init; } = string.Empty;

    public string From { get; init; } = string.Empty;

    public string Subject { get; init; } = string.Empty;

    public string Body { get; init; } = string.Empty;

    public DateTimeOffset ReceivedAt { get; init; }
}
