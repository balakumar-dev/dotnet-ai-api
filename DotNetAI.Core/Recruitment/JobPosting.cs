namespace DotNetAI.Core.Recruitment;

public sealed class JobPosting
{
    public string Title { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Location Location { get; set; } = new();
    public Compensation Compensation { get; set; } = new();
    public List<string> RequiredSkills { get; set; } = new();
    public List<string> PreferredSkills { get; set; } = new();
    public int? YearsOfExperience { get; set; }
    public Level Level { get; set; } = Level.Mid;
    public string EmploymentType { get; set; } = "Full-time";
    public DateTime? PostedAt { get; set; } = DateTime.UtcNow;
}

public sealed class ResumeAnalysis
{
    public string CandidateName { get; set; } = string.Empty;
    public int? YearsOfExperience { get; set; }
    public List<string> Skills { get; set; } = new();
    public List<string> Certifications { get; set; } = new();
    public Education[] Educations { get; set; } = Array.Empty<Education>();
    public Experience[] Experiences { get; set; } = Array.Empty<Experience>();
    public List<string> Strengths { get; set; } = new();
    public List<string> AreasForImprovement { get; set; } = new();
}

public sealed class Candidate
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ResumeAnalysis Resume { get; set; } = new();
    public double CompatibilityScore { get; set; }
}

public sealed class MatchResult
{
    public JobPosting Job { get; set; } = new();
    public List<Candidate> MatchedCandidates { get; set; } = new();
    public List<Candidate> RecommendedCandidates { get; set; } = new();
}

public sealed class InterviewPrep
{
    public JobPosting Job { get; set; } = new();
    public List<InterviewQuestion> Questions { get; set; } = new();
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

public sealed class InterviewQuestion
{
    public string Question { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public Difficulty Difficulty { get; set; } = Difficulty.Medium;
    public List<string> ExpectedBehaviors { get; set; } = new();
}

public sealed class OfferLetter
{
    public string CandidateName { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public JobPosting Job { get; set; } = new();
    public string Body { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

public sealed class Location
{
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Country { get; set; } = "United States";
    public bool IsRemote { get; set; } = false;
}

public sealed class Compensation
{
    public int? MinSalary { get; set; }
    public int? MaxSalary { get; set; }
    public string Currency { get; set; } = "USD";
    public bool IncludesBenefits { get; set; } = true;
    public string Equity { get; set; } = string.Empty;
}

public sealed class Education
{
    public string Institution { get; set; } = string.Empty;
    public string Degree { get; set; } = string.Empty;
    public string FieldOfStudy { get; set; } = string.Empty;
    public int? YearCompleted { get; set; }
}

public sealed class Experience
{
    public string Company { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int? StartYear { get; set; }
    public int? EndYear { get; set; }
    public bool IsCurrent { get; set; } = false;
}

public enum Level
{
    Junior,
    Mid,
    Senior,
    Lead,
    Principal
}

public enum Difficulty
{
    Easy,
    Medium,
    Hard,
    Expert
}