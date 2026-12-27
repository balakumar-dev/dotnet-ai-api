namespace DotNetAI.Core.DTOs.Recruitment;

public sealed class CandidateMatchingRequest
{
    public string JobDescription { get; set; } = string.Empty;
    public List<string> CandidateResumes { get; set; } = new();
    public int TopK { get; set; } = 5;
}