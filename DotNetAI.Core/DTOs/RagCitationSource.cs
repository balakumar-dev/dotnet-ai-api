namespace DotNetAI.Core.DTOs;

public sealed class RagCitationSource
{
    public string FileName { get; set; } = string.Empty;

    public string ChunkId { get; set; } = string.Empty;

    public float Score { get; set; }
}
