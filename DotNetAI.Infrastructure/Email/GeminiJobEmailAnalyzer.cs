using System.Text.Json;
using DotNetAI.Core;
using DotNetAI.Core.DTOs;
using DotNetAI.Core.Interfaces;
using DotNetAI.Core.Prompts;
using DotNetAI.Infrastructure.AI;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using GeminiSchemaType = Google.GenAI.Types.Type;

namespace DotNetAI.Infrastructure.Email;

public sealed class GeminiJobEmailAnalyzer : IJobEmailAnalyzer
{
    private static readonly Schema AnalysisSchema = new()
    {
        Type = GeminiSchemaType.Object,
        Required = ["isJobRelated", "companyName", "roleName", "jobDescription", "requiredSkills"],
        Properties = new Dictionary<string, Schema>
        {
            ["isJobRelated"]    = new Schema { Type = GeminiSchemaType.Boolean },
            ["companyName"]     = new Schema { Type = GeminiSchemaType.String },
            ["roleName"]        = new Schema { Type = GeminiSchemaType.String },
            ["jobDescription"]  = new Schema { Type = GeminiSchemaType.String },
            ["requiredSkills"]  = new Schema
            {
                Type  = GeminiSchemaType.Array,
                Items = new Schema { Type = GeminiSchemaType.String }
            }
        }
    };

    private readonly GeminiOptions _geminiOptions;
    private readonly AiOptions _aiOptions;
    private readonly JobSeekerOptions _jobSeekerOptions;
    private readonly ILogger<GeminiJobEmailAnalyzer> _logger;
    private readonly Lazy<Client> _client;

    public GeminiJobEmailAnalyzer(
        IOptions<GeminiOptions> geminiOptions,
        IOptions<AiOptions> aiOptions,
        IOptions<JobSeekerOptions> jobSeekerOptions,
        ILogger<GeminiJobEmailAnalyzer> logger)
    {
        _geminiOptions    = geminiOptions.Value;
        _aiOptions        = aiOptions.Value;
        _jobSeekerOptions = jobSeekerOptions.Value;
        _logger           = logger;
        _client           = new Lazy<Client>(() => new Client(apiKey: _geminiOptions.ApiKey));
    }

    public async Task<JobEmailAnalysis> AnalyzeAsync(
        EmailMessage email,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(email);

        string prompt = PromptTemplates.CreateJobAnalysisPrompt(
            $"Subject: {email.Subject}\n\n{email.Body}");

        var config = new GenerateContentConfig
        {
            SystemInstruction = new Content
            {
                Parts = [new Part { Text = PromptTemplates.JobEmailAnalysisSystem }]
            },
            ResponseMimeType = "application/json",
            ResponseSchema    = AnalysisSchema,
            MaxOutputTokens   = 500,
            Temperature       = 0.1f
        };

        try
        {
            var response = await _client.Value.Models.GenerateContentAsync(
                model: _geminiOptions.Model,
                contents: prompt,
                config: config);

            string? json = response.Candidates?[0].Content?.Parts?[0].Text;

            if (string.IsNullOrWhiteSpace(json))
            {
                throw new AiProviderException("Gemini returned an empty analysis response.", statusCode: 502);
            }

            JobEmailAnalysis? analysis = JsonSerializer.Deserialize<JobEmailAnalysis>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (analysis is null)
            {
                throw new AiProviderException("Failed to deserialize job email analysis.", statusCode: 502);
            }

            _logger.LogInformation(
                "Email '{Subject}' analyzed. IsJobRelated={IsJob}, Role={Role}",
                email.Subject, analysis.IsJobRelated, analysis.RoleName);

            return analysis;
        }
        catch (AiProviderException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Job email analysis failed for message {MessageId}.", email.MessageId);
            throw new AiProviderException("Failed to analyze email. Please try again.", statusCode: 502);
        }
    }

    public async Task<string> GenerateDraftReplyAsync(
        EmailMessage email,
        JobEmailAnalysis analysis,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(analysis);

        string prompt = PromptTemplates.CreateDraftReplyPrompt(
            companyName:      analysis.CompanyName,
            roleName:         analysis.RoleName,
            jobDescription:   analysis.JobDescription,
            requiredSkills:   analysis.RequiredSkills,
            candidateName:    _jobSeekerOptions.Name,
            currentRole:      _jobSeekerOptions.CurrentRole,
            yearsExperience:  _jobSeekerOptions.YearsOfExperience,
            candidateSkills:  _jobSeekerOptions.Skills);

        var config = new GenerateContentConfig
        {
            SystemInstruction = new Content
            {
                Parts = [new Part { Text = PromptTemplates.DraftReplySystem }]
            },
            MaxOutputTokens = 400,
            Temperature     = 0.4f
        };

        try
        {
            var response = await _client.Value.Models.GenerateContentAsync(
                model: _geminiOptions.Model,
                contents: prompt,
                config: config);

            string? text = response.Candidates?[0].Content?.Parts?[0].Text;

            if (string.IsNullOrWhiteSpace(text))
            {
                throw new AiProviderException("Gemini returned an empty draft reply.", statusCode: 502);
            }

            _logger.LogInformation(
                "Draft reply generated for '{Role}' at '{Company}'.",
                analysis.RoleName, analysis.CompanyName);

            return text.Trim();
        }
        catch (AiProviderException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Draft reply generation failed for message {MessageId}.", email.MessageId);
            throw new AiProviderException("Failed to generate draft reply. Please try again.", statusCode: 502);
        }
    }
}
