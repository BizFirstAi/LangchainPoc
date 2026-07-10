using System.Text.Json;
using System.Web;
using LangChainAgentApi.Models;

namespace LangChainAgentApi.Services;

public class DuckDuckGoService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<DuckDuckGoService> _logger;

    public DuckDuckGoService(HttpClient httpClient, ILogger<DuckDuckGoService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<SearchResponse> SearchAsync(string query, int maxResults = 3)
    {
        try
        {
            var encoded = HttpUtility.UrlEncode(query);
            var url = $"https://api.duckduckgo.com/?q={encoded}&format=json&no_html=1&skip_disambig=1";

            var response = await _httpClient.GetStringAsync(url);
            using var doc = JsonDocument.Parse(response);
            var root = doc.RootElement;

            var results = new List<SearchResult>();

            // Abstract (main result)
            var abstractText = root.TryGetProperty("Abstract", out var abs)
                ? abs.GetString() : null;
            var abstractUrl = root.TryGetProperty("AbstractURL", out var absUrl)
                ? absUrl.GetString() : null;
            var abstractSource = root.TryGetProperty("AbstractSource", out var absSrc)
                ? absSrc.GetString() : null;

            if (!string.IsNullOrWhiteSpace(abstractText))
            {
                results.Add(new SearchResult
                {
                    Title   = abstractSource ?? "DuckDuckGo",
                    Snippet = abstractText,
                    Url     = abstractUrl ?? ""
                });
            }

            // Related topics
            if (root.TryGetProperty("RelatedTopics", out var topics))
            {
                foreach (var topic in topics.EnumerateArray())
                {
                    if (results.Count >= maxResults) break;

                    var text = topic.TryGetProperty("Text", out var t) ? t.GetString() : null;
                    var firstUrl = topic.TryGetProperty("FirstURL", out var u) ? u.GetString() : null;

                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        results.Add(new SearchResult
                        {
                            Title   = "Related",
                            Snippet = text,
                            Url     = firstUrl ?? ""
                        });
                    }
                }
            }

            // Fallback if nothing found
            if (results.Count == 0)
            {
                results.Add(new SearchResult
                {
                    Title   = "No results",
                    Snippet = $"No DuckDuckGo results found for: {query}",
                    Url     = ""
                });
            }

            return new SearchResponse { Query = query, Results = results };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DuckDuckGo search failed for query: {Query}", query);
            return new SearchResponse
            {
                Query   = query,
                Results = new List<SearchResult>
                {
                    new() { Title = "Error", Snippet = ex.Message, Url = "" }
                }
            };
        }
    }
}