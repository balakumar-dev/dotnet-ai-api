using DotNetAI.Core.Recruitment;

namespace DotNetAI.Core.DTOs.Recruitment;

public sealed class InterviewPrepRequest
{
    public JobPosting Job { get; set; } = new();
    public int QuestionCount { get; set; } = 10;
}