using DotNetAI.Core.DTOs;

namespace DotNetAI.Core.Interfaces;

public interface IEmailDraftStore
{
    void Save(EmailDraft draft);

    EmailDraft? GetById(string draftId);

    IReadOnlyList<EmailDraft> GetAll();

    void UpdateBody(string draftId, string subject, string body);

    void MarkSent(string draftId);
}
