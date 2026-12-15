namespace DotNetAI.Infrastructure.Email;

public sealed class JobSeekerOptions
{
    public const string SectionName = "JobSeeker";

    public string Name { get; set; } = string.Empty;

    public string CurrentRole { get; set; } = string.Empty;

    public int YearsOfExperience { get; set; } = 1;

    public List<string> Skills { get; set; } = [];

    public List<string> PreferredRoles { get; set; } = [];
}
