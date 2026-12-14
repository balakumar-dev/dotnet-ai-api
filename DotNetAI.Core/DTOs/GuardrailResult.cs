namespace DotNetAI.Core.DTOs;

public sealed class GuardrailResult
{
    public bool IsAllowed { get; init; }

    public string? RejectionReason { get; init; }

    public static GuardrailResult Allow() => new() { IsAllowed = true };

    public static GuardrailResult Reject(string reason) => new() { IsAllowed = false, RejectionReason = reason };
}
