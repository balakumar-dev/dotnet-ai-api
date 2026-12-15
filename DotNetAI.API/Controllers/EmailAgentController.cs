using DotNetAI.Core;
using DotNetAI.Core.DTOs;
using DotNetAI.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DotNetAI.API.Controllers;

[ApiController]
[Route("api/email")]
public sealed class EmailAgentController : ControllerBase
{
    private readonly IEmailService _emailService;
    private readonly IJobEmailAnalyzer _analyzer;
    private readonly IEmailDraftStore _draftStore;
    private readonly ILogger<EmailAgentController> _logger;

    public EmailAgentController(
        IEmailService emailService,
        IJobEmailAnalyzer analyzer,
        IEmailDraftStore draftStore,
        ILogger<EmailAgentController> logger)
    {
        _emailService = emailService;
        _analyzer     = analyzer;
        _draftStore   = draftStore;
        _logger       = logger;
    }

    /// <summary>
    /// Fetch recent inbox emails. Returns all emails; client can filter by isJobRelated after calling /analyze.
    /// </summary>
    [HttpGet("inbox")]
    [ProducesResponseType(typeof(IReadOnlyList<EmailMessage>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IReadOnlyList<EmailMessage>>> GetInbox(
        [FromQuery] int count = 20,
        CancellationToken cancellationToken = default)
    {
        try
        {
            IReadOnlyList<EmailMessage> emails = await _emailService.FetchInboxAsync(count, cancellationToken);
            return Ok(emails);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Email configuration error.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch inbox.");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "Failed to connect to email server. Check credentials and try again." });
        }
    }

    /// <summary>
    /// AI analyzes a single email to determine if it is job-related and extract job details.
    /// </summary>
    [HttpPost("analyze/{messageId}")]
    [ProducesResponseType(typeof(JobEmailAnalysis), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<JobEmailAnalysis>> Analyze(
        string messageId,
        [FromBody] EmailMessage email,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(messageId))
        {
            return BadRequest(new { error = "messageId is required." });
        }

        if (email is null || string.IsNullOrWhiteSpace(email.Body))
        {
            return BadRequest(new { error = "Email body is required for analysis." });
        }

        try
        {
            JobEmailAnalysis analysis = await _analyzer.AnalyzeAsync(email, cancellationToken);
            return Ok(analysis);
        }
        catch (AiProviderException ex)
        {
            _logger.LogError(ex, "AI analysis failed for message {MessageId}.", messageId);
            return StatusCode(ex.StatusCode, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Generates an AI draft reply for a job-related email. Saves draft for review before sending.
    /// </summary>
    [HttpPost("drafts")]
    [ProducesResponseType(typeof(EmailDraft), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EmailDraft>> CreateDraft(
        [FromBody] CreateDraftRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Email?.Body))
        {
            return BadRequest(new { error = "Email is required." });
        }

        try
        {
            JobEmailAnalysis analysis = request.Analysis
                ?? await _analyzer.AnalyzeAsync(request.Email, cancellationToken);

            if (!analysis.IsJobRelated)
            {
                return BadRequest(new { error = "This email does not appear to be job-related. Cannot generate a reply." });
            }

            string replyBody = await _analyzer.GenerateDraftReplyAsync(request.Email, analysis, cancellationToken);

            var draft = new EmailDraft
            {
                DraftId           = Guid.NewGuid().ToString("N"),
                OriginalMessageId = request.Email.MessageId,
                To                = request.Email.From,
                Subject           = $"Re: {request.Email.Subject}",
                Body              = replyBody,
                Analysis          = analysis,
                CreatedAt         = DateTimeOffset.UtcNow,
                Status            = EmailDraftStatus.Pending
            };

            _draftStore.Save(draft);

            _logger.LogInformation(
                "Draft {DraftId} created for message {MessageId}.",
                draft.DraftId, request.Email.MessageId);

            return CreatedAtAction(nameof(GetDraft), new { draftId = draft.DraftId }, draft);
        }
        catch (AiProviderException ex)
        {
            _logger.LogError(ex, "AI draft generation failed.");
            return StatusCode(ex.StatusCode, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Get a single draft by ID.
    /// </summary>
    [HttpGet("drafts/{draftId}")]
    [ProducesResponseType(typeof(EmailDraft), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<EmailDraft> GetDraft(string draftId)
    {
        EmailDraft? draft = _draftStore.GetById(draftId);
        return draft is null ? NotFound(new { error = "Draft not found." }) : Ok(draft);
    }

    /// <summary>
    /// List all pending and sent drafts.
    /// </summary>
    [HttpGet("drafts")]
    [ProducesResponseType(typeof(IReadOnlyList<EmailDraft>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<EmailDraft>> GetDrafts()
    {
        return Ok(_draftStore.GetAll());
    }

    /// <summary>
    /// Edit a draft's subject or body before sending.
    /// </summary>
    [HttpPut("drafts/{draftId}")]
    [ProducesResponseType(typeof(EmailDraft), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<EmailDraft> UpdateDraft(string draftId, [FromBody] UpdateDraftRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Body))
        {
            return BadRequest(new { error = "Body is required." });
        }

        try
        {
            _draftStore.UpdateBody(draftId, request.Subject ?? string.Empty, request.Body);
            EmailDraft? updated = _draftStore.GetById(draftId);
            return Ok(updated);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = "Draft not found." });
        }
    }

    /// <summary>
    /// Send an approved draft via SMTP. Draft must be in Pending status.
    /// </summary>
    [HttpPost("drafts/{draftId}/send")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SendDraft(string draftId, CancellationToken cancellationToken = default)
    {
        EmailDraft? draft = _draftStore.GetById(draftId);

        if (draft is null)
        {
            return NotFound(new { error = "Draft not found." });
        }

        if (draft.Status == EmailDraftStatus.Sent)
        {
            return Conflict(new { error = "This draft has already been sent." });
        }

        try
        {
            await _emailService.SendEmailAsync(draft, cancellationToken);
            _draftStore.MarkSent(draftId);

            _logger.LogInformation("Draft {DraftId} sent to {To}.", draftId, draft.To);
            return Ok(new { message = $"Email sent to {draft.To}.", draftId });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Email configuration error.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send draft {DraftId}.", draftId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "Failed to send email. Check credentials and try again." });
        }
    }
}

public sealed class CreateDraftRequest
{
    public EmailMessage Email { get; set; } = null!;

    /// <summary>Optional — if already analyzed, pass the result to skip a second AI call.</summary>
    public JobEmailAnalysis? Analysis { get; set; }
}

public sealed class UpdateDraftRequest
{
    public string? Subject { get; set; }

    public string Body { get; set; } = string.Empty;
}
