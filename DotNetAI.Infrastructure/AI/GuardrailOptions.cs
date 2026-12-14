namespace DotNetAI.Infrastructure.AI;

public sealed class GuardrailOptions
{
    public const string SectionName = "Guardrails";

    public bool Enabled { get; set; } = true;

    public int MaxMessageLength { get; set; } = 1000;

    /// <summary>
    /// Exact phrases that are always blocked regardless of context.
    /// </summary>
    public List<string> BlockedPhrases { get; set; } = [];
}
