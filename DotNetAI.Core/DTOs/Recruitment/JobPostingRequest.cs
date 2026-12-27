namespace DotNetAI.Core.DTOs.Recruitment;

public sealed class JobPostingRequest
{
    public string RoleName { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<string> RequiredSkills { get; set; } = new();
    public List<string> PreferredSkills { get; set; } = new();
    public int? YearsOfExperience { get; set; }
    public string Level { get; set; } = "Mid";
    public string Location { get; set; } = string.Empty;
    public bool IsRemote { get; set; } = false;
}