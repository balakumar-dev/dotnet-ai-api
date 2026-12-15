using DotNetAI.Core.DTOs;
using DotNetAI.Core.Interfaces;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Search;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace DotNetAI.Infrastructure.Email;

public sealed class MailKitEmailService : IEmailService
{
    private readonly EmailOptions _options;
    private readonly ILogger<MailKitEmailService> _logger;

    public MailKitEmailService(IOptions<EmailOptions> options, ILogger<MailKitEmailService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<EmailMessage>> FetchInboxAsync(
        int count = 20,
        CancellationToken cancellationToken = default)
    {
        ValidateCredentials();

        using var client = new ImapClient();

        await client.ConnectAsync(_options.ImapHost, _options.ImapPort, SecureSocketOptions.SslOnConnect, cancellationToken);
        await client.AuthenticateAsync(_options.Username, _options.Password, cancellationToken);

        IMailFolder inbox = client.Inbox;
        await inbox.OpenAsync(FolderAccess.ReadOnly, cancellationToken);

        int total = inbox.Count;
        int start = Math.Max(0, total - count);
        IList<IMessageSummary> summaries = await inbox.FetchAsync(
            start, total - 1,
            MessageSummaryItems.UniqueId | MessageSummaryItems.Envelope,
            cancellationToken);

        var messages = new List<EmailMessage>();

        foreach (IMessageSummary summary in summaries.OrderByDescending(s => s.Date))
        {
            try
            {
                MimeMessage? message = await inbox.GetMessageAsync(summary.UniqueId, cancellationToken);
                if (message is null) continue;

                string body = message.TextBody ?? message.HtmlBody ?? string.Empty;
                // Strip basic HTML tags if HTML-only
                if (string.IsNullOrWhiteSpace(message.TextBody) && !string.IsNullOrWhiteSpace(message.HtmlBody))
                {
                    body = System.Text.RegularExpressions.Regex.Replace(body, "<[^>]+>", " ");
                    body = System.Text.RegularExpressions.Regex.Replace(body, @"\s{2,}", " ").Trim();
                }

                messages.Add(new EmailMessage
                {
                    MessageId = summary.UniqueId.ToString(),
                    From = message.From.ToString(),
                    Subject = message.Subject ?? "(no subject)",
                    Body = body.Length > 4000 ? body[..4000] : body,
                    ReceivedAt = summary.Date
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to fetch message {Uid}.", summary.UniqueId);
            }
        }

        await client.DisconnectAsync(quit: true, cancellationToken);

        _logger.LogInformation("Fetched {Count} emails from {Provider} inbox.", messages.Count, _options.Provider);
        return messages;
    }

    public async Task SendEmailAsync(EmailDraft draft, CancellationToken cancellationToken = default)
    {
        ValidateCredentials();

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(_options.Username));
        message.To.Add(MailboxAddress.Parse(draft.To));
        message.Subject = draft.Subject;
        message.Body = new TextPart("plain") { Text = draft.Body };

        // Send via SMTP
        using var smtpClient = new SmtpClient();
        await smtpClient.ConnectAsync(_options.SmtpHost, _options.SmtpPort, SecureSocketOptions.StartTls, cancellationToken);
        await smtpClient.AuthenticateAsync(_options.Username, _options.Password, cancellationToken);
        await smtpClient.SendAsync(message, cancellationToken);
        await smtpClient.DisconnectAsync(quit: true, cancellationToken);

        _logger.LogInformation("Email sent to {To} with subject '{Subject}'.", draft.To, draft.Subject);

        // Append to Sent folder so it appears in Gmail/Yahoo Sent Mail
        await AppendToSentFolderAsync(message, cancellationToken);
    }

    private async Task AppendToSentFolderAsync(MimeMessage message, CancellationToken cancellationToken)
    {
        try
        {
            using var imapClient = new ImapClient();
            await imapClient.ConnectAsync(_options.ImapHost, _options.ImapPort, SecureSocketOptions.SslOnConnect, cancellationToken);
            await imapClient.AuthenticateAsync(_options.Username, _options.Password, cancellationToken);

            // Gmail uses "[Gmail]/Sent Mail", Yahoo uses "Sent"
            string sentFolderName = _options.Provider.Equals("Yahoo", StringComparison.OrdinalIgnoreCase)
                ? "Sent"
                : "[Gmail]/Sent Mail";

            IMailFolder? sentFolder = null;
            try
            {
                sentFolder = await imapClient.GetFolderAsync(sentFolderName, cancellationToken);
            }
            catch
            {
                // Fallback: search personal namespaces
                foreach (FolderNamespace ns in imapClient.PersonalNamespaces)
                {
                    IMailFolder root = await imapClient.GetFolderAsync(ns.Path, cancellationToken);
                    IEnumerable<IMailFolder> subfolders = await root.GetSubfoldersAsync(cancellationToken: cancellationToken);
                    sentFolder = subfolders.FirstOrDefault(f =>
                        f.Name.Contains("Sent", StringComparison.OrdinalIgnoreCase));
                    if (sentFolder is not null) break;
                }
            }

            if (sentFolder is not null)
            {
                await sentFolder.OpenAsync(FolderAccess.ReadWrite, cancellationToken);
                await sentFolder.AppendAsync(message, MessageFlags.Seen, cancellationToken);
                await sentFolder.CloseAsync(expunge: false, cancellationToken);
                _logger.LogInformation("Message appended to '{SentFolder}'.", sentFolderName);
            }
            else
            {
                _logger.LogWarning("Sent folder not found. Email was sent but won't appear in Sent folder.");
            }

            await imapClient.DisconnectAsync(quit: true, cancellationToken);
        }
        catch (Exception ex)
        {
            // Non-fatal: email was already sent, just couldn't save to Sent folder
            _logger.LogWarning(ex, "Could not append message to Sent folder. Email was delivered successfully.");
        }
    }

    private void ValidateCredentials()
    {
        if (string.IsNullOrWhiteSpace(_options.Username))
        {
            throw new InvalidOperationException(
                "Email:Username is not configured. Store it in User Secrets — never in appsettings.json: " +
                "dotnet user-secrets set \"Email:Username\" \"you@gmail.com\"");
        }

        if (string.IsNullOrWhiteSpace(_options.Password))
        {
            throw new InvalidOperationException(
                "Email:Password is not configured. Store it in User Secrets — never in appsettings.json: " +
                "dotnet user-secrets set \"Email:Password\" \"your-app-password\"");
        }
    }
}
