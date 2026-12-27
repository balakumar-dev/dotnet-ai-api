using DotNetAI.Core.Recruitment;

namespace DotNetAI.Core.DTOs.Recruitment;

public sealed class OfferLetterRequest
{
    public string CandidateName { get; set; } = string.Empty;
    public JobPosting Job { get; set; } = new();
    public CompensationDetails Compensation { get; set; } = new();
}

public sealed class CompensationDetails
{
    public string Salary { get; set; } = string.Empty;
    public string Equity { get; set; } = string.Empty;
    public string Benefits { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
}