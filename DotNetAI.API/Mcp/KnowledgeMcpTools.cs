using System.ComponentModel;
using DotNetAI.Core.DTOs;
using DotNetAI.Core.Interfaces;
using ModelContextProtocol.Server;

namespace DotNetAI.API.Mcp;

[McpServerToolType]
public sealed class KnowledgeMcpTools
{
    private readonly IKnowledgeSearchService _searchService;
    private readonly IDocumentIngestionService _ingestionService;
    private readonly IVectorStore _vectorStore;

    public KnowledgeMcpTools(
        IKnowledgeSearchService searchService,
        IDocumentIngestionService ingestionService,
        IVectorStore vectorStore)
    {
        _searchService = searchService;
        _ingestionService = ingestionService;
        _vectorStore = vectorStore;
    }

    [McpServerTool(Name = "search_knowledge_base")]
    [Description("Search the DotNetAI knowledge base for documents relevant to a query. Returns matching document chunks with their source file names and relevance scores.")]
    public async Task<string> SearchKnowledgeBase(
        [Description("The search query")] string query,
        [Description("Maximum number of results to return (default 3)")] int topK = 3)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return "Error: query is required.";
        }

        try
        {
            KnowledgeSearchResponse results = await _searchService.SearchAsync(
                new KnowledgeSearchRequest { Query = query, TopK = topK });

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

    [McpServerTool(Name = "list_documents")]
    [Description("List all documents currently available in the DotNetAI knowledge base.")]
    public Task<string> ListDocuments()
    {
        IReadOnlyList<KnowledgeDocumentInfo> docs = _vectorStore.GetDocuments();

        if (docs.Count == 0)
        {
            return Task.FromResult("No documents are currently in the knowledge base.");
        }

        string list = string.Join("\n", docs.Select(d => $"- {d.FileName} ({d.ChunkCount} chunks)"));
        return Task.FromResult($"Documents in knowledge base ({docs.Count} total):\n{list}");
    }

    [McpServerTool(Name = "ingest_text_document")]
    [Description("Add a plain text document to the DotNetAI knowledge base so it can be searched.")]
    public async Task<string> IngestTextDocument(
        [Description("A unique file name for the document, e.g. 'my-notes.md'")] string fileName,
        [Description("The full text content of the document")] string content)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return "Error: fileName is required.";
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            return "Error: content is required.";
        }

        try
        {
            using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content));
            DocumentIngestionResult result = await _ingestionService.IngestAsync(fileName, stream);
            return $"Document '{result.FileName}' ingested successfully: {result.ChunkCount} chunks created.";
        }
        catch (Exception ex)
        {
            return $"Error ingesting document: {ex.Message}";
        }
    }
}
