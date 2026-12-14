namespace DotNetAI.Core.DTOs;

public sealed class AgentResponse
{
    public string Response { get; set; } = string.Empty;

    public IReadOnlyList<string> ToolsUsed { get; set; } = [];
}
