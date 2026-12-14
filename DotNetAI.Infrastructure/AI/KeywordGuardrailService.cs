using DotNetAI.Core.DTOs;
using DotNetAI.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DotNetAI.Infrastructure.AI;

public sealed class KeywordGuardrailService : IGuardrailService
{
    private readonly GuardrailOptions _options;
    private readonly ILogger<KeywordGuardrailService> _logger;

    public KeywordGuardrailService(IOptions<GuardrailOptions> options, ILogger<KeywordGuardrailService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public Task<GuardrailResult> ValidateAsync(string message, CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return Task.FromResult(GuardrailResult.Allow());
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            return Task.FromResult(GuardrailResult.Reject("Message cannot be empty."));
        }

        if (message.Length > _options.MaxMessageLength)
        {
            _logger.LogWarning("Guardrail blocked a message exceeding max length ({Length} chars).", message.Length);
            return Task.FromResult(GuardrailResult.Reject(
                $"Message exceeds the maximum allowed length of {_options.MaxMessageLength} characters."));
        }

        foreach (string phrase in _options.BlockedPhrases)
        {
            if (message.Contains(phrase, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Guardrail blocked a message containing a blocked phrase.");
                return Task.FromResult(GuardrailResult.Reject("Message contains disallowed content."));
            }
        }

        return Task.FromResult(GuardrailResult.Allow());
    }
}
