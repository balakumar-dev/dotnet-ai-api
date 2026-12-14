using DotNetAI.Core.DTOs;

namespace DotNetAI.Core.Interfaces;

public interface IGuardrailService
{
    Task<GuardrailResult> ValidateAsync(string message, CancellationToken cancellationToken = default);
}
