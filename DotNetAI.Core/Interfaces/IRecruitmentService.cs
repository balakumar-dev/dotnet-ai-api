using DotNetAI.Core.Recruitment;
using DotNetAI.Core.DTOs.Recruitment;

namespace DotNetAI.Core.Interfaces;

public interface IRecruitmentService
{
    Task<JobPosting> OptimizeJobPostingAsync(JobPostingRequest request, CancellationToken cancellationToken = default);

    Task<ResumeAnalysis> AnalyzeResumeAsync(string resumeText, CancellationToken cancellationToken = default);

    Task<MatchResult> MatchCandidatesAsync(CandidateMatchingRequest request, CancellationToken cancellationToken = default);

    Task<InterviewPrep> GenerateInterviewQuestionsAsync(InterviewPrepRequest request, CancellationToken cancellationToken = default);

    Task<OfferLetter> GenerateOfferLetterAsync(OfferLetterRequest request, CancellationToken cancellationToken = default);
}