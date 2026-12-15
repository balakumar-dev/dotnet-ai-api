using System.Collections.Concurrent;
using DotNetAI.Core.DTOs;
using DotNetAI.Core.Interfaces;

namespace DotNetAI.Infrastructure.Email;

public sealed class InMemoryEmailDraftStore : IEmailDraftStore
{
    private readonly ConcurrentDictionary<string, EmailDraft> _drafts = new();

    public void Save(EmailDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        _drafts[draft.DraftId] = draft;
    }

    public EmailDraft? GetById(string draftId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(draftId);
        return _drafts.TryGetValue(draftId, out EmailDraft? draft) ? draft : null;
    }

    public IReadOnlyList<EmailDraft> GetAll() =>
        _drafts.Values.OrderByDescending(d => d.CreatedAt).ToList();

    public void UpdateBody(string draftId, string subject, string body)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(draftId);

        if (!_drafts.TryGetValue(draftId, out EmailDraft? draft))
        {
            throw new KeyNotFoundException($"Draft '{draftId}' not found.");
        }

        draft.Subject = subject;
        draft.Body    = body;
    }

    public void MarkSent(string draftId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(draftId);

        if (!_drafts.TryGetValue(draftId, out EmailDraft? draft))
        {
            throw new KeyNotFoundException($"Draft '{draftId}' not found.");
        }

        draft.Status = EmailDraftStatus.Sent;
    }
}
