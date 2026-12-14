using DotNetAI.Core;
using DotNetAI.Core.DTOs;
using DotNetAI.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DotNetAI.API.Controllers;

[ApiController]
[Route("api/chat")]
[EnableRateLimiting("chat")]
public class ChatController : ControllerBase
{
    private readonly IAIService _aiService;
    private readonly IRagChatService _ragChatService;
    private readonly IGuardrailService _guardrailService;
    private readonly ILogger<ChatController> _logger;

    public ChatController(
        IAIService aiService,
        IRagChatService ragChatService,
        IGuardrailService guardrailService,
        ILogger<ChatController> logger)
    {
        _aiService = aiService;
        _ragChatService = ragChatService;
        _guardrailService = guardrailService;
        _logger = logger;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ChatResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ChatResponse>> Chat(
        [FromBody] ChatRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new { error = "Message is required." });
        }

        GuardrailResult guardrail = await _guardrailService.ValidateAsync(request.Message, cancellationToken);
        if (!guardrail.IsAllowed)
        {
            return BadRequest(new { error = guardrail.RejectionReason });
        }

        try
        {
            ChatResponse response = await _aiService.ChatAsync(request, cancellationToken);
            return Ok(response);
        }
        catch (AiProviderException ex)
        {
            _logger.LogError(ex, "Chat request failed due to an AI provider error.");
            return StatusCode(ex.StatusCode, new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Chat request failed due to a configuration error.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = ex.Message });
        }
    }

    [HttpPost("knowledge")]
    [ProducesResponseType(typeof(RagChatResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<RagChatResponse>> KnowledgeChat(
        [FromBody] ChatRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new { error = "Message is required." });
        }

        GuardrailResult guardrail = await _guardrailService.ValidateAsync(request.Message, cancellationToken);
        if (!guardrail.IsAllowed)
        {
            return BadRequest(new { error = guardrail.RejectionReason });
        }

        try
        {
            RagChatResponse response = await _ragChatService.AskAsync(request, cancellationToken);
            return Ok(response);
        }
        catch (AiProviderException ex)
        {
            _logger.LogError(ex, "RAG chat request failed due to an AI provider error.");
            return StatusCode(ex.StatusCode, new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "RAG chat request failed due to a configuration error.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = ex.Message });
        }
    }

    [HttpPost("analyze")]
    [ProducesResponseType(typeof(TopicAnalysis), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<TopicAnalysis>> Analyze(
        [FromBody] ChatRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new { error = "Message is required." });
        }

        GuardrailResult guardrail = await _guardrailService.ValidateAsync(request.Message, cancellationToken);
        if (!guardrail.IsAllowed)
        {
            return BadRequest(new { error = guardrail.RejectionReason });
        }

        try
        {
            TopicAnalysis analysis = await _aiService.AnalyzeTopicAsync(request, cancellationToken);
            return Ok(analysis);
        }
        catch (AiProviderException ex)
        {
            _logger.LogError(ex, "Topic analysis failed due to an AI provider error.");
            return StatusCode(ex.StatusCode, new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Topic analysis failed due to a configuration error.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = ex.Message });
        }
    }
}
