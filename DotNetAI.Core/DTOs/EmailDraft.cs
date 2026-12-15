namespace DotNetAI.Core.DTOs;

public sealed class EmailDraft
{
    public string DraftId { get; init; } = string.Empty;

    public string OriginalMessageId { get; init; } = string.Empty;

    public string To { get; init; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public JobEmailAnalysis Analysis { get; init; } = new();

    public DateTimeOffset CreatedAt { get; init; }

    public EmailDraftStatus Status { get; set; } = EmailDraftStatus.Pending;
}

public enum EmailDraftStatus
{
    Pending,
    Sent
}
