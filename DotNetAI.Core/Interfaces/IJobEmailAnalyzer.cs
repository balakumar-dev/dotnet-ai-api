using DotNetAI.Core.DTOs;

namespace DotNetAI.Core.Interfaces;

public interface IJobEmailAnalyzer
{
    Task<JobEmailAnalysis> AnalyzeAsync(EmailMessage email, CancellationToken cancellationToken = default);

    Task<string> GenerateDraftReplyAsync(EmailMessage email, JobEmailAnalysis analysis, CancellationToken cancellationToken = default);
}
