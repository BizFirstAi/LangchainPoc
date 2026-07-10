using System.Text;
using System.Text.Json;
using LangChainAgentApi.Models;

namespace LangChainAgentApi.Services;

public class LangChainAgentService : IAgentService
{
    private readonly ILogger<LangChainAgentService> _logger;
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;

    private const string DefaultSystemPrompt =
        "You are a helpful AI assistant. Answer concisely and accurately.";

    public LangChainAgentService(
        ILogger<LangChainAgentService> logger,
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _configuration = configuration;
        _httpClient = httpClientFactory.CreateClient();
    }

    public async Task<AgentResponse> RunAsync(AgentRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
            return Fail(request.Text, "Input text cannot be empty.");

        try
        {
            var ollamaBaseUrl = _configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";
            var chatModel = _configuration["Ollama:ChatModel"] ?? "llama3.2";

            var systemPrompt = !string.IsNullOrWhiteSpace(request.SystemPrompt)
                ? request.SystemPrompt
                : (_configuration["Agent:SystemPrompt"] ?? DefaultSystemPrompt);

            var payload = new
            {
                model = chatModel,
                messages = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user",   content = request.Text }
                },
                stream = false
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var httpResponse = await _httpClient.PostAsync(
                $"{ollamaBaseUrl}/api/chat", content, cancellationToken);

            var responseBody = await httpResponse.Content.ReadAsStringAsync(cancellationToken);

            if (!httpResponse.IsSuccessStatusCode)
                return Fail(request.Text, $"Ollama error {httpResponse.StatusCode}: {responseBody}");

            using var doc = JsonDocument.Parse(responseBody);
            var responseText = doc.RootElement
                .GetProperty("message")
                .GetProperty("content")
                .GetString() ?? "(no response)";

            return new AgentResponse
            {
                Success   = true,
                InputText = request.Text,
                Response  = responseText,
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Agent call failed.");
            return Fail(request.Text, ex.Message);
        }
    }

    private static AgentResponse Fail(string input, string error) =>
        new()
        {
            Success   = false,
            InputText = input,
            Response  = string.Empty,
            Error     = error,
        };
}