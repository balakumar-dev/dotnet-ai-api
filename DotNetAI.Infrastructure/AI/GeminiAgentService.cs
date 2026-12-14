using DotNetAI.Core;
using DotNetAI.Core.DTOs;
using DotNetAI.Core.Interfaces;
using DotNetAI.Core.Prompts;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using GeminiSchemaType = Google.GenAI.Types.Type;

namespace DotNetAI.Infrastructure.AI;

public sealed class GeminiAgentService : IAgentService
{
    private const int MaxIterations = 5;
    private const string ToolSearchKnowledge = "search_knowledge_base";
    private const string ToolListDocuments = "list_documents";

    private readonly GeminiOptions _options;
    private readonly AiOptions _aiOptions;
    private readonly IKnowledgeSearchService _searchService;
    private readonly IVectorStore _vectorStore;
    private readonly ILogger<GeminiAgentService> _logger;
    private readonly Lazy<Client> _client;

    private static readonly IReadOnlyList<Tool> AgentTools =
    [
        new Tool
        {
            FunctionDeclarations =
            [
                new FunctionDeclaration
                {
                    Name = ToolSearchKnowledge,
                    Description = "Search the knowledge base for documents relevant to a query. Use this when the user asks about specific topics covered in the uploaded documentation.",
                    Parameters = new Schema
                    {
                        Type = GeminiSchemaType.Object,
                        Properties = new Dictionary<string, Schema>
                        {
                            ["query"] = new Schema
                            {
                                Type = GeminiSchemaType.String,
                                Description = "The search query to find relevant document chunks"
                            },
                            ["top_k"] = new Schema
                            {
                                Type = GeminiSchemaType.Integer,
                                Description = "Maximum number of results to return (default 3)"
                            }
                        },
                        Required = ["query"]
                    }
                },
                new FunctionDeclaration
                {
                    Name = ToolListDocuments,
                    Description = "List all documents currently available in the knowledge base.",
                    Parameters = new Schema
                    {
                        Type = GeminiSchemaType.Object,
                        Properties = new Dictionary<string, Schema>()
                    }
                }
            ]
        }
    ];

    public GeminiAgentService(
        IOptions<GeminiOptions> options,
        IOptions<AiOptions> aiOptions,
        IKnowledgeSearchService searchService,
        IVectorStore vectorStore,
        ILogger<GeminiAgentService> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(aiOptions);

        _options = options.Value;
        _aiOptions = aiOptions.Value;
        _searchService = searchService;
        _vectorStore = vectorStore;
        _logger = logger;
        _client = new Lazy<Client>(CreateClient);
    }

    public async Task<AgentResponse> RunAsync(AgentRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Message);

        var config = new GenerateContentConfig
        {
            SystemInstruction = new Content
            {
                Parts = [new Part { Text = PromptTemplates.DotNetAssistantSystem }]
            },
            Tools = new List<Tool>(AgentTools),
            MaxOutputTokens = _aiOptions.MaxOutputTokens,
            Temperature = _aiOptions.Temperature
        };

        var contents = new List<Content>
        {
            new() { Role = "user", Parts = [new Part { Text = request.Message }] }
        };

        var toolsUsed = new List<string>();

        for (int iteration = 0; iteration < MaxIterations; iteration++)
        {
            GenerateContentResponse response;
            try
            {
                response = await _client.Value.Models.GenerateContentAsync(
                    model: _options.Model,
                    contents: contents,
                    config: config);
            }
            catch (Exception ex) when (IsUnauthorized(ex))
            {
                throw new AiProviderException(
                    "Gemini rejected the API key. Check the Gemini:ApiKey value stored in User Secrets.",
                    statusCode: 401);
            }
            catch (Exception ex) when (IsQuotaExceeded(ex))
            {
                throw new AiProviderException(
                    "Gemini quota or rate limit was exceeded. Wait a minute and retry.",
                    statusCode: 429);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Gemini agent request failed on iteration {Iteration}.", iteration);
                throw new AiProviderException("The AI service is currently unavailable.", statusCode: 502);
            }

            Content? modelContent = response.Candidates?[0].Content;
            if (modelContent is null)
            {
                throw new AiProviderException("Gemini returned an empty response.", statusCode: 502);
            }

            // Check for function call
            Part? functionCallPart = modelContent.Parts?.FirstOrDefault(p => p.FunctionCall is not null);

            if (functionCallPart?.FunctionCall is { } functionCall)
            {
                _logger.LogInformation(
                    "Agent iteration {Iteration}: calling tool '{Tool}'.",
                    iteration, functionCall.Name);

                // Add model's function call to history
                contents.Add(modelContent);

                string toolResult = await ExecuteToolAsync(functionCall, cancellationToken);

                if (!toolsUsed.Contains(functionCall.Name!))
                {
                    toolsUsed.Add(functionCall.Name!);
                }

                // Add function response back to history
                var functionResponse = new Content
                {
                    Role = "user",
                    Parts =
                    [
                        new Part
                        {
                            FunctionResponse = new FunctionResponse
                            {
                                Name = functionCall.Name,
                                Response = new Dictionary<string, object> { ["output"] = toolResult }
                            }
                        }
                    ]
                };
                contents.Add(functionResponse);
            }
            else
            {
                // Final text response
                string? text = modelContent.Parts?.FirstOrDefault(p => p.Text is not null)?.Text;

                if (string.IsNullOrWhiteSpace(text))
                {
                    throw new AiProviderException("Gemini returned an empty final response.", statusCode: 502);
                }

                _logger.LogInformation(
                    "Agent completed in {Iterations} iteration(s). Tools used: [{Tools}]",
                    iteration + 1, string.Join(", ", toolsUsed));

                return new AgentResponse { Response = text, ToolsUsed = toolsUsed };
            }
        }

        // Max iterations reached — return whatever the last response was
        _logger.LogWarning("Agent reached max iterations ({Max}) without a final text response.", MaxIterations);
        throw new AiProviderException(
            "The agent could not complete the request within the allowed number of steps.",
            statusCode: 502);
    }

    private async Task<string> ExecuteToolAsync(FunctionCall functionCall, CancellationToken cancellationToken)
    {
        switch (functionCall.Name)
        {
            case ToolSearchKnowledge:
            {
                string query = functionCall.Args?.TryGetValue("query", out object? qVal) == true
                    ? qVal?.ToString() ?? string.Empty
                    : string.Empty;

                int topK = functionCall.Args?.TryGetValue("top_k", out object? kVal) == true
                    && int.TryParse(kVal?.ToString(), out int parsedK)
                    ? parsedK
                    : 3;

                if (string.IsNullOrWhiteSpace(query))
                {
                    return "Error: query parameter is required.";
                }

                try
                {
                    KnowledgeSearchResponse results = await _searchService.SearchAsync(
                        new KnowledgeSearchRequest { Query = query, TopK = topK },
                        cancellationToken);

                    if (results.Results.Count == 0)
                    {
                        return "No relevant documents found for the query.";
                    }

                    return string.Join("\n\n", results.Results.Select(r =>
                        $"[{r.Document} / chunk {r.ChunkId}] (score: {r.Score:F2})\n{r.Content}"));
                }
                catch (InvalidOperationException ex) when (ex.Message.Contains("Knowledge base is empty"))
                {
                    return "The knowledge base is empty. No documents have been uploaded yet.";
                }
            }

            case ToolListDocuments:
            {
                IReadOnlyList<KnowledgeDocumentInfo> docs = _vectorStore.GetDocuments();
                if (docs.Count == 0)
                {
                    return "No documents are currently in the knowledge base.";
                }

                return string.Join("\n", docs.Select(d => $"- {d.FileName} ({d.ChunkCount} chunks)"));
            }

            default:
                _logger.LogWarning("Agent called unknown tool '{Tool}'.", functionCall.Name);
                return $"Unknown tool: {functionCall.Name}";
        }
    }

    private Client CreateClient()
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new InvalidOperationException(
                "Gemini:ApiKey is not configured. Create a free key at https://aistudio.google.com/apikey and store it in User Secrets.");
        }

        return new Client(apiKey: _options.ApiKey);
    }

    private static bool IsUnauthorized(Exception ex)
    {
        string msg = ex.ToString();
        return msg.Contains("401", StringComparison.Ordinal) ||
               msg.Contains("UNAUTHENTICATED", StringComparison.OrdinalIgnoreCase) ||
               msg.Contains("API key", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsQuotaExceeded(Exception ex)
    {
        string msg = ex.ToString();
        return msg.Contains("429", StringComparison.Ordinal) ||
               msg.Contains("RESOURCE_EXHAUSTED", StringComparison.OrdinalIgnoreCase) ||
               msg.Contains("quota", StringComparison.OrdinalIgnoreCase);
    }
}
