using System.Net.Http.Headers;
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
        _httpClient = httpClientFactory.CreateClient("OpenAI");
    }

    public async Task<AgentResponse> RunAsync(AgentRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
            return Fail(request.Text, "Input text cannot be empty.");

        try
        {
            var apiKey = _configuration["OpenAI:ApiKey"]
                         ?? throw new InvalidOperationException("OpenAI:ApiKey is not configured.");

            var modelId = _configuration["OpenAI:ModelId"] ?? "gpt-4o-mini";

            var systemPrompt = !string.IsNullOrWhiteSpace(request.SystemPrompt)
                ? request.SystemPrompt
                : (_configuration["Agent:SystemPrompt"] ?? DefaultSystemPrompt);

            var payload = new
            {
                model = modelId,
                messages = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user",   content = request.Text }
                }
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post,
                "https://api.openai.com/v1/chat/completions");
            httpRequest.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", apiKey);
            httpRequest.Content = content;

            var httpResponse = await _httpClient.SendAsync(httpRequest, cancellationToken);
            var responseBody = await httpResponse.Content.ReadAsStringAsync(cancellationToken);

            if (!httpResponse.IsSuccessStatusCode)
                return Fail(request.Text, $"OpenAI error {httpResponse.StatusCode}: {responseBody}");

            using var doc = JsonDocument.Parse(responseBody);
            var responseText = doc.RootElement
                .GetProperty("choices")[0]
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