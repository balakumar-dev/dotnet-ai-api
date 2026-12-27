using DotNetAI.Core;
using DotNetAI.Core.DTOs;
using DotNetAI.Core.DTOs.Recruitment;
using DotNetAI.Core.Interfaces;
using DotNetAI.Core.Recruitment;
using Microsoft.AspNetCore.Mvc;

namespace DotNetAI.API.Controllers;

[ApiController]
[Route("api/recruitment")]
public class RecruitmentController : ControllerBase
{
    private readonly IRecruitmentService _recruitmentService;
    private readonly IGuardrailService _guardrailService;
    private readonly ILogger<RecruitmentController> _logger;

    public RecruitmentController(
        IRecruitmentService recruitmentService,
        IGuardrailService guardrailService,
        ILogger<RecruitmentController> logger)
    {
        _recruitmentService = recruitmentService;
        _guardrailService = guardrailService;
        _logger = logger;
    }

    [HttpPost("job-posting")]
    [ProducesResponseType(typeof(JobPosting), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<JobPosting>> OptimizeJobPosting(
        [FromBody] JobPostingRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.RoleName))
        {
            return BadRequest(new { error = "Role name is required." });
        }

        GuardrailResult guardrail = await _guardrailService.ValidateAsync(request.RoleName, cancellationToken);
        if (!guardrail.IsAllowed)
        {
            return BadRequest(new { error = guardrail.RejectionReason });
        }

        try
        {
            JobPosting posting = await _recruitmentService.OptimizeJobPostingAsync(request, cancellationToken);
            return Ok(posting);
        }
        catch (AiProviderException ex)
        {
            _logger.LogError(ex, "Job posting optimization failed due to an AI provider error.");
            return StatusCode(ex.StatusCode, new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Job posting optimization failed due to a configuration error.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = ex.Message });
        }
    }

    [HttpPost("analyze-resume")]
    [ProducesResponseType(typeof(ResumeAnalysis), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ResumeAnalysis>> AnalyzeResume(
        [FromBody] ResumeAnalysisRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.ResumeText))
        {
            return BadRequest(new { error = "Resume text is required." });
        }

        GuardrailResult guardrail = await _guardrailService.ValidateAsync(request.ResumeText, cancellationToken);
        if (!guardrail.IsAllowed)
        {
            return BadRequest(new { error = guardrail.RejectionReason });
        }

        try
        {
            ResumeAnalysis analysis = await _recruitmentService.AnalyzeResumeAsync(request.ResumeText, cancellationToken);
            return Ok(analysis);
        }
        catch (AiProviderException ex)
        {
            _logger.LogError(ex, "Resume analysis failed due to an AI provider error.");
            return StatusCode(ex.StatusCode, new { error = ex.Message });
        }
    }

    [HttpPost("match-candidates")]
    [ProducesResponseType(typeof(MatchResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MatchResult>> MatchCandidates(
        [FromBody] CandidateMatchingRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.JobDescription))
        {
            return BadRequest(new { error = "Job description is required." });
        }

        if (request.CandidateResumes == null || !request.CandidateResumes.Any())
        {
            return BadRequest(new { error = "At least one candidate resume is required." });
        }

        GuardrailResult guardrail = await _guardrailService.ValidateAsync(request.JobDescription, cancellationToken);
        if (!guardrail.IsAllowed)
        {
            return BadRequest(new { error = guardrail.RejectionReason });
        }

        try
        {
            MatchResult result = await _recruitmentService.MatchCandidatesAsync(request, cancellationToken);
            return Ok(result);
        }
        catch (AiProviderException ex)
        {
            _logger.LogError(ex, "Candidate matching failed due to an AI provider error.");
            return StatusCode(ex.StatusCode, new { error = ex.Message });
        }
    }

    [HttpPost("interview-prep")]
    [ProducesResponseType(typeof(InterviewPrep), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<InterviewPrep>> GenerateInterviewQuestions(
        [FromBody] InterviewPrepRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null || request.Job is null || string.IsNullOrWhiteSpace(request.Job.Title))
        {
            return BadRequest(new { error = "Job title is required." });
        }

        try
        {
            InterviewPrep prep = await _recruitmentService.GenerateInterviewQuestionsAsync(request, cancellationToken);
            return Ok(prep);
        }
        catch (AiProviderException ex)
        {
            _logger.LogError(ex, "Interview preparation failed due to an AI provider error.");
            return StatusCode(ex.StatusCode, new { error = ex.Message });
        }
    }

    [HttpPost("offer-letter")]
    [ProducesResponseType(typeof(OfferLetter), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OfferLetter>> GenerateOfferLetter(
        [FromBody] OfferLetterRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.CandidateName))
        {
            return BadRequest(new { error = "Candidate name is required." });
        }

        if (request.Job is null || string.IsNullOrWhiteSpace(request.Job.Title))
        {
            return BadRequest(new { error = "Job title is required." });
        }

        try
        {
            OfferLetter letter = await _recruitmentService.GenerateOfferLetterAsync(request, cancellationToken);
            return Ok(letter);
        }
        catch (AiProviderException ex)
        {
            _logger.LogError(ex, "Offer letter generation failed due to an AI provider error.");
            return StatusCode(ex.StatusCode, new { error = ex.Message });
        }
    }
}