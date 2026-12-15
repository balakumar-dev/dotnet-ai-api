namespace DotNetAI.Infrastructure.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary>"Gmail" or "Yahoo"</summary>
    public string Provider { get; set; } = "Gmail";

    public string ImapHost { get; set; } = "imap.gmail.com";

    public int ImapPort { get; set; } = 993;

    public string SmtpHost { get; set; } = "smtp.gmail.com";

    public int SmtpPort { get; set; } = 587;

    public string Username { get; set; } = string.Empty;

    /// <summary>App Password — set via User Secrets, never appsettings.json.</summary>
    public string Password { get; set; } = string.Empty;

    public int FetchCount { get; set; } = 20;
}
