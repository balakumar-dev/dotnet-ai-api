using System.Text.Json;
using DotNetAI.Core;
using DotNetAI.Core.DTOs.Recruitment;
using DotNetAI.Core.Interfaces;
using DotNetAI.Core.Prompts;
using DotNetAI.Core.Recruitment;
using DotNetAI.Infrastructure.AI;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SchemaType = Google.GenAI.Types.Type;
using RecruitmentCandidate = DotNetAI.Core.Recruitment.Candidate;

namespace DotNetAI.Infrastructure.Recruitment;

public sealed class RecruitmentService : IRecruitmentService
{
    private static readonly Schema JobPostingSchema = new()
    {
        Type = SchemaType.Object,
        Required = ["title", "company", "description", "location", "requiredSkills", "level"],
        Properties = new Dictionary<string, Schema>
        {
            ["title"] = new Schema { Type = SchemaType.String },
            ["company"] = new Schema { Type = SchemaType.String },
            ["description"] = new Schema { Type = SchemaType.String },
            ["location"] = new Schema
            {
                Type = SchemaType.Object,
                Properties = new Dictionary<string, Schema>
                {
                    ["city"] = new Schema { Type = SchemaType.String },
                    ["state"] = new Schema { Type = SchemaType.String },
                    ["country"] = new Schema { Type = SchemaType.String },
                    ["isRemote"] = new Schema { Type = SchemaType.Boolean }
                }
            },
            ["requiredSkills"] = new Schema
            {
                Type = SchemaType.Array,
                Items = new Schema { Type = SchemaType.String }
            },
            ["preferredSkills"] = new Schema
            {
                Type = SchemaType.Array,
                Items = new Schema { Type = SchemaType.String }
            },
            ["yearsOfExperience"] = new Schema { Type = SchemaType.Integer },
            ["level"] = new Schema
            {
                Type = SchemaType.String,
                Enum = ["Junior", "Mid", "Senior", "Lead", "Principal"]
            },
            ["employmentType"] = new Schema { Type = SchemaType.String }
        }
    };

    private static readonly Schema ResumeAnalysisSchema = new()
    {
        Type = SchemaType.Object,
        Required = ["candidateName", "yearsOfExperience", "skills"],
        Properties = new Dictionary<string, Schema>
        {
            ["candidateName"] = new Schema { Type = SchemaType.String },
            ["yearsOfExperience"] = new Schema { Type = SchemaType.Integer },
            ["skills"] = new Schema
            {
                Type = SchemaType.Array,
                Items = new Schema { Type = SchemaType.String }
            },
            ["certifications"] = new Schema
            {
                Type = SchemaType.Array,
                Items = new Schema { Type = SchemaType.String }
            },
            ["educations"] = new Schema
            {
                Type = SchemaType.Array,
                Items = new Schema
                {
                    Type = SchemaType.Object,
                    Properties = new Dictionary<string, Schema>
                    {
                        ["institution"] = new Schema { Type = SchemaType.String },
                        ["degree"] = new Schema { Type = SchemaType.String },
                        ["fieldOfStudy"] = new Schema { Type = SchemaType.String },
                        ["yearCompleted"] = new Schema { Type = SchemaType.Integer }
                    }
                }
            },
            ["experiences"] = new Schema
            {
                Type = SchemaType.Array,
                Items = new Schema
                {
                    Type = SchemaType.Object,
                    Properties = new Dictionary<string, Schema>
                    {
                        ["company"] = new Schema { Type = SchemaType.String },
                        ["title"] = new Schema { Type = SchemaType.String },
                        ["description"] = new Schema { Type = SchemaType.String },
                        ["startYear"] = new Schema { Type = SchemaType.Integer },
                        ["endYear"] = new Schema { Type = SchemaType.Integer },
                        ["isCurrent"] = new Schema { Type = SchemaType.Boolean }
                    }
                }
            }
        }
    };

    private static readonly Schema InterviewQuestionsSchema = new()
    {
        Type = SchemaType.Object,
        Properties = new Dictionary<string, Schema>
        {
            ["questions"] = new Schema
            {
                Type = SchemaType.Array,
                Items = new Schema
                {
                    Type = SchemaType.Object,
                    Properties = new Dictionary<string, Schema>
                    {
                        ["question"] = new Schema { Type = SchemaType.String },
                        ["category"] = new Schema { Type = SchemaType.String },
                        ["difficulty"] = new Schema
                        {
                            Type = SchemaType.String,
                            Enum = ["Easy", "Medium", "Hard", "Expert"]
                        },
                        ["expectedBehaviors"] = new Schema
                        {
                            Type = SchemaType.Array,
                            Items = new Schema { Type = SchemaType.String }
                        }
                    }
                }
            }
        }
    };

    private readonly IAIService _aiService;
    private readonly ILogger<RecruitmentService> _logger;
    private readonly Lazy<Client> _client;

    public RecruitmentService(
        IAIService aiService,
        IOptions<GeminiOptions> geminiOptions,
        ILogger<RecruitmentService> logger)
    {
        _aiService = aiService;
        _logger = logger;
        _client = new Lazy<Client>(() => new Client(apiKey: geminiOptions.Value.ApiKey));
    }

    public async Task<JobPosting> OptimizeJobPostingAsync(JobPostingRequest request, CancellationToken cancellationToken = default)
    {
        string prompt = PromptTemplates.CreateJobPostingOptimizationPrompt(
            request.RoleName, request.Company, request.Description,
            request.RequiredSkills, request.PreferredSkills, request.YearsOfExperience,
            request.Location, request.IsRemote);

        var config = new GenerateContentConfig
        {
            SystemInstruction = new Content
            {
                Parts = [new Part { Text = PromptTemplates.JobPostingOptimizationSystem }]
            },
            ResponseMimeType = "application/json",
            ResponseSchema = JobPostingSchema,
            MaxOutputTokens = 1000,
            Temperature = 0.3f
        };

        try
        {
            var response = await _client.Value.Models.GenerateContentAsync(
                model: "gemini-2.5-flash",
                contents: prompt,
                config: config);

            string? json = response.Candidates?[0].Content?.Parts?[0].Text;

            if (string.IsNullOrWhiteSpace(json))
            {
                throw new AiProviderException("Gemini returned an empty response.", statusCode: 502);
            }

            var posting = JsonSerializer.Deserialize<JobPosting>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return posting ?? new JobPosting();
        }
        catch (AiProviderException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Job posting optimization failed.");
            throw new AiProviderException("Failed to optimize job posting. Please try again.", statusCode: 502);
        }
    }

    public async Task<ResumeAnalysis> AnalyzeResumeAsync(string resumeText, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(resumeText))
        {
            throw new ArgumentException("Resume text cannot be empty.", nameof(resumeText));
        }

        string prompt = PromptTemplates.CreateResumeAnalysisPrompt(resumeText);

        var config = new GenerateContentConfig
        {
            SystemInstruction = new Content
            {
                Parts = [new Part { Text = PromptTemplates.ResumeAnalysisSystem }]
            },
            ResponseMimeType = "application/json",
            ResponseSchema = ResumeAnalysisSchema,
            MaxOutputTokens = 800,
            Temperature = 0.1f
        };

        try
        {
            var response = await _client.Value.Models.GenerateContentAsync(
                model: "gemini-2.5-flash",
                contents: prompt,
                config: config);

            string? json = response.Candidates?[0].Content?.Parts?[0].Text;

            if (string.IsNullOrWhiteSpace(json))
            {
                throw new AiProviderException("Gemini returned an empty response.", statusCode: 502);
            }

            var analysis = JsonSerializer.Deserialize<ResumeAnalysis>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return analysis ?? new ResumeAnalysis();
        }
        catch (AiProviderException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Resume analysis failed.");
            throw new AiProviderException("Failed to analyze resume. Please try again.", statusCode: 502);
        }
    }

    public async Task<MatchResult> MatchCandidatesAsync(CandidateMatchingRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.JobDescription))
        {
            throw new ArgumentException("Job description cannot be empty.", nameof(request.JobDescription));
        }

        if (request.CandidateResumes == null || !request.CandidateResumes.Any())
        {
            throw new ArgumentException("At least one candidate resume is required.", nameof(request.CandidateResumes));
        }

        var matches = new List<RecruitmentCandidate>();

        foreach (string resume in request.CandidateResumes)
        {
            ResumeAnalysis analysis = await AnalyzeResumeAsync(resume, cancellationToken);

            int skillMatches = analysis.Skills.Count(s => request.JobDescription.Contains(s, StringComparison.OrdinalIgnoreCase));
            int totalSkills = Math.Max(analysis.Skills.Count, 1);
            double skillMatchScore = (double)skillMatches / totalSkills;
            double overallScore = skillMatchScore * 0.7 + (analysis.YearsOfExperience.HasValue ? analysis.YearsOfExperience.Value / 20.0 : 0) * 0.3;

            matches.Add(new RecruitmentCandidate
            {
                Resume = analysis,
                CompatibilityScore = Math.Round(overallScore, 2)
            });
        }

        matches.Sort((a, b) => b.CompatibilityScore.CompareTo(a.CompatibilityScore));

        int topK = Math.Min(5, matches.Count);
        return new MatchResult
        {
            Job = new JobPosting { Description = request.JobDescription },
            MatchedCandidates = matches.Take(topK).ToList(),
            RecommendedCandidates = matches.Take(Math.Min(3, matches.Count)).ToList()
        };
    }

    public async Task<InterviewPrep> GenerateInterviewQuestionsAsync(InterviewPrepRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null || request.Job is null || string.IsNullOrWhiteSpace(request.Job.Title))
        {
            throw new ArgumentException("Job title is required.", nameof(request));
        }

        string prompt = PromptTemplates.CreateInterviewPrepPrompt(
            request.Job.Title, request.Job.Description + " Required skills: " + string.Join(", ", request.Job.RequiredSkills), request.QuestionCount);

        var config = new GenerateContentConfig
        {
            SystemInstruction = new Content
            {
                Parts = [new Part { Text = PromptTemplates.InterviewPreparationSystem }]
            },
            ResponseMimeType = "application/json",
            ResponseSchema = InterviewQuestionsSchema,
            MaxOutputTokens = 2000,
            Temperature = 0.4f
        };

        try
        {
            var response = await _client.Value.Models.GenerateContentAsync(
                model: "gemini-2.5-flash",
                contents: prompt,
                config: config);

            string? json = response.Candidates?[0].Content?.Parts?[0].Text;

            if (string.IsNullOrWhiteSpace(json))
            {
                throw new AiProviderException("Gemini returned an empty response.", statusCode: 502);
            }

            var result = JsonSerializer.Deserialize<InterviewPrep>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return result ?? new InterviewPrep();
        }
        catch (AiProviderException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Interview preparation failed.");
            throw new AiProviderException("Failed to generate interview questions. Please try again.", statusCode: 502);
        }
    }

    public async Task<OfferLetter> GenerateOfferLetterAsync(OfferLetterRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.CandidateName))
        {
            throw new ArgumentException("Candidate name cannot be empty.", nameof(request.CandidateName));
        }

        if (request.Job is null || string.IsNullOrWhiteSpace(request.Job.Title))
        {
            throw new ArgumentException("Job title is required.", nameof(request.Job));
        }

        string compensation = $"Salary: {request.Compensation.Salary}, Equity: {request.Compensation.Equity}, Benefits: {request.Compensation.Benefits}";
        string prompt = PromptTemplates.CreateOfferLetterPrompt(
            request.CandidateName, request.Job.Company, request.Job.Title, compensation, "Not specified", request.Compensation.Benefits);

        var config = new GenerateContentConfig
        {
            SystemInstruction = new Content
            {
                Parts = [new Part { Text = PromptTemplates.OfferLetterGenerationSystem }]
            },
            MaxOutputTokens = 300,
            Temperature = 0.4f
        };

        try
        {
            var response = await _client.Value.Models.GenerateContentAsync(
                model: "gemini-2.5-flash",
                contents: prompt,
                config: config);

            string? text = response.Candidates?[0].Content?.Parts?[0].Text;

            if (string.IsNullOrWhiteSpace(text))
            {
                throw new AiProviderException("Gemini returned an empty response.", statusCode: 502);
            }

            return new OfferLetter
            {
                CandidateName = request.CandidateName,
                Company = request.Job.Company,
                Job = request.Job,
                Body = text.Trim()
            };
        }
        catch (AiProviderException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Offer letter generation failed.");
            throw new AiProviderException("Failed to generate offer letter. Please try again.", statusCode: 502);
        }
    }
}