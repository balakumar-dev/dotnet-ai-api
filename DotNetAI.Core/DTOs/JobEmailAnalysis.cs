namespace DotNetAI.Core.DTOs;

public sealed class JobEmailAnalysis
{
    public bool IsJobRelated { get; set; }

    public string CompanyName { get; set; } = string.Empty;

    public string RoleName { get; set; } = string.Empty;

    public string JobDescription { get; set; } = string.Empty;

    public List<string> RequiredSkills { get; set; } = [];
}
