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
    private readonly IConversationChatService _conversationChatService;
    private readonly IConversationStore _conversationStore;
    private readonly IAgentService _agentService;
    private readonly ILogger<ChatController> _logger;

    public ChatController(
        IAIService aiService,
        IRagChatService ragChatService,
        IGuardrailService guardrailService,
        IConversationChatService conversationChatService,
        IConversationStore conversationStore,
        IAgentService agentService,
        ILogger<ChatController> logger)
    {
        _aiService = aiService;
        _ragChatService = ragChatService;
        _guardrailService = guardrailService;
        _conversationChatService = conversationChatService;
        _conversationStore = conversationStore;
        _agentService = agentService;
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

    [HttpPost("session")]
    [ProducesResponseType(typeof(SessionedChatResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<SessionedChatResponse>> SessionChat(
        [FromBody] SessionedChatRequest request,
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
            SessionedChatResponse response = await _conversationChatService.ChatAsync(request, cancellationToken);
            return Ok(response);
        }
        catch (AiProviderException ex)
        {
            _logger.LogError(ex, "Session chat failed due to an AI provider error.");
            return StatusCode(ex.StatusCode, new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Session chat failed due to a configuration error.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = ex.Message });
        }
    }

    [HttpDelete("session/{sessionId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult DeleteSession(string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return BadRequest(new { error = "SessionId is required." });
        }

        bool deleted = _conversationStore.DeleteSession(sessionId);
        return deleted ? NoContent() : NotFound(new { error = "Session not found." });
    }

    [HttpPost("agent")]
    [ProducesResponseType(typeof(AgentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AgentResponse>> Agent(
        [FromBody] AgentRequest request,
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
            AgentResponse response = await _agentService.RunAsync(request, cancellationToken);
            return Ok(response);
        }
        catch (AiProviderException ex)
        {
            _logger.LogError(ex, "Agent request failed due to an AI provider error.");
            return StatusCode(ex.StatusCode, new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Agent request failed due to a configuration error.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = ex.Message });
        }
    }
}
