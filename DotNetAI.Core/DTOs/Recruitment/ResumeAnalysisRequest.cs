namespace DotNetAI.Core.DTOs.Recruitment;

public sealed class ResumeAnalysisRequest
{
    public string ResumeText { get; set; } = string.Empty;
    public string JobDescription { get; set; } = string.Empty;
}