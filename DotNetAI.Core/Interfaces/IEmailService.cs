using DotNetAI.Core.DTOs;

namespace DotNetAI.Core.Interfaces;

public interface IEmailService
{
    Task<IReadOnlyList<EmailMessage>> FetchInboxAsync(int count = 20, CancellationToken cancellationToken = default);

    Task SendEmailAsync(EmailDraft draft, CancellationToken cancellationToken = default);
}
