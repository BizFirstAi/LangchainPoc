using Npgsql;
using LangChainAgentApi.Models;
using System.Text;
using System.Text.Json;

namespace LangChainAgentApi.Services;

public class RagService
{
    private readonly ILogger<RagService> _logger;
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;

    public RagService(ILogger<RagService> logger, IConfiguration configuration, IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _configuration = configuration;
        _httpClient = httpClientFactory.CreateClient();
    }

    private async Task<float[]> GetEmbeddingAsync(string text)
    {
        var ollamaBaseUrl = _configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";
        var embedModel = _configuration["Ollama:EmbedModel"] ?? "nomic-embed-text";

        var payload = new { model = embedModel, prompt = text };
        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync($"{ollamaBaseUrl}/api/embeddings", content);
        var responseBody = await response.Content.ReadAsStringAsync();

        using var doc = JsonDocument.Parse(responseBody);
        var embeddingArray = doc.RootElement.GetProperty("embedding");

        var result = new float[embeddingArray.GetArrayLength()];
        int i = 0;
        foreach (var val in embeddingArray.EnumerateArray())
            result[i++] = val.GetSingle();

        return result;
    }

    public async Task<List<Document>> SearchDocumentsAsync(string query, int topK = 3)
    {
        var embedding = await GetEmbeddingAsync(query);
        var vectorLiteral = "[" + string.Join(",", embedding) + "]";

        var connectionString = _configuration.GetConnectionString("PostgreSQL")!;
        var documents = new List<Document>();

        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        var sql = @"SELECT id, content, metadata, created_at
                    FROM documents
                    ORDER BY embedding <=> @embedding::vector
                    LIMIT @topK";

        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("embedding", vectorLiteral);
        cmd.Parameters.AddWithValue("topK", topK);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            documents.Add(new Document
            {
                Id = reader.GetInt32(0),
                Content = reader.GetString(1),
                Metadata = reader.IsDBNull(2) ? null : reader.GetString(2),
                CreatedAt = reader.GetDateTime(3),
            });
        }
        return documents;
    }

    public async Task<RagResponse> AskAsync(RagRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var docs = await SearchDocumentsAsync(request.Question, request.TopK);

            var contextBuilder = new StringBuilder();
            if (docs.Count > 0)
            {
                contextBuilder.AppendLine("Use the following information to answer the question:");
                for (int i = 0; i < docs.Count; i++)
                    contextBuilder.AppendLine($"[Document {i + 1}]: {docs[i].Content}");
            }
            else
            {
                contextBuilder.AppendLine("No relevant documents found. Answer based on general knowledge.");
            }

            var ollamaBaseUrl = _configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";
            var chatModel = _configuration["Ollama:ChatModel"] ?? "llama3.2";

            var payload = new
            {
                model = chatModel,
                messages = new[]
                {
                    new { role = "system", content = $"You are a helpful assistant.\n{contextBuilder}" },
                    new { role = "user", content = request.Question }
                },
                stream = false
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var httpResponse = await _httpClient.PostAsync(
                $"{ollamaBaseUrl}/api/chat", content, cancellationToken);
            var responseBody = await httpResponse.Content.ReadAsStringAsync(cancellationToken);

            if (!httpResponse.IsSuccessStatusCode)
                return new RagResponse { Success = false, Question = request.Question, Error = responseBody };

            using var doc = JsonDocument.Parse(responseBody);
            var answer = doc.RootElement
                .GetProperty("message")
                .GetProperty("content")
                .GetString() ?? "";

            return new RagResponse { Success = true, Question = request.Question, Answer = answer, SourceDocuments = docs };
        }
        catch (Exception ex)
        {
            return new RagResponse { Success = false, Question = request.Question, Error = ex.Message };
        }
    }

    public async Task<Document> AddDocumentAsync(DocumentRequest request)
    {
        var embedding = await GetEmbeddingAsync(request.Content);
        var vectorLiteral = "[" + string.Join(",", embedding) + "]";

        var connectionString = _configuration.GetConnectionString("PostgreSQL")!;
        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        var sql = @"INSERT INTO documents (content, metadata, embedding)
                    VALUES (@content, @metadata, @embedding::vector)
                    RETURNING id, content, metadata, created_at";

        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("content", request.Content);
        cmd.Parameters.AddWithValue("metadata", (object?)request.Metadata ?? DBNull.Value);
        cmd.Parameters.AddWithValue("embedding", vectorLiteral);

        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();

        return new Document
        {
            Id = reader.GetInt32(0),
            Content = reader.GetString(1),
            Metadata = reader.IsDBNull(2) ? null : reader.GetString(2),
            CreatedAt = reader.GetDateTime(3)
        };
    }

    public async Task<List<Document>> GetAllDocumentsAsync()
    {
        var connectionString = _configuration.GetConnectionString("PostgreSQL")!;
        var documents = new List<Document>();

        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            "SELECT id, content, metadata, created_at FROM documents ORDER BY created_at DESC", conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            documents.Add(new Document
            {
                Id = reader.GetInt32(0),
                Content = reader.GetString(1),
                Metadata = reader.IsDBNull(2) ? null : reader.GetString(2),
                CreatedAt = reader.GetDateTime(3)
            });
        }
        return documents;
    }
}