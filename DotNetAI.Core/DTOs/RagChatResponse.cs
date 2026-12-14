namespace DotNetAI.Core.DTOs;

public sealed class RagChatResponse
{
    public string Response { get; set; } = string.Empty;

    public IReadOnlyList<RagCitationSource> Sources { get; set; } = [];
}
