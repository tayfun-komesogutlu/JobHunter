using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using JobHunter.Application.DTOs;
using JobHunter.Application.Interfaces;
using JobHunter.Infrastructure.AI;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

namespace JobHunter.Infrastructure.Services;

public class GeminiCvAnalyzerService : ICvAnalyzerService
{
    private readonly HttpClient _httpClient;
    private readonly GeminiOptions _options;
    private readonly ILogger<GeminiCvAnalyzerService> _logger;

    public GeminiCvAnalyzerService(HttpClient httpClient, IOptions<GeminiOptions> options, ILogger<GeminiCvAnalyzerService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<CvAnalysisResultDto> AnalyzeCvAsync(string cvText, string? modelName = null, CancellationToken ct = default)
    {
        var apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? _options.ApiKey;
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new CvAnalysisResultDto
            {
                SearchTerms = ".NET, C#, Software Engineer",
                AiSummary = "Experienced software engineer.",
                Skills = new List<string> { ".NET", "C#" }
            };
        }

        try
        {
            var prompt = $@"
Analyze the following CV text and extract structured information.
Return a JSON object with these exact fields:
- searchTerms: A comma-separated string of job search keywords/titles based on the CV (e.g. "".NET Developer, Senior Software Engineer, Backend Engineer"").
- aiSummary: A brief professional summary including years of experience, seniority level, and key domains (e.g. ""Senior Software Engineer with 6+ years of experience in backend development and .NET ecosystem."").
- skills: A JSON array of technical skills extracted from the CV (e.g. ["".NET"", ""C#"", ""SQL""]).

CV Text:
{cvText}
";

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                },
                generationConfig = new
                {
                    response_mime_type = "application/json"
                }
            };

            var modelToUse = !string.IsNullOrWhiteSpace(modelName) ? modelName : _options.Model;
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{modelToUse}:generateContent?key={apiKey}";
            
            var response = await _httpClient.PostAsJsonAsync(url, requestBody, ct);
            if (response.IsSuccessStatusCode)
            {
                var jsonResponse = await response.Content.ReadFromJsonAsync<GeminiResponse>(cancellationToken: ct);
                var textResponse = jsonResponse?.Candidates?[0].Content?.Parts?[0].Text;

                if (!string.IsNullOrWhiteSpace(textResponse))
                {
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var parsed = JsonSerializer.Deserialize<CvAnalysisResultDto>(textResponse, options);
                    if (parsed != null)
                    {
                        return parsed;
                    }
                }
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning("Gemini API error during CV analysis: {Error}", error);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing CV with Gemini");
        }

        return new CvAnalysisResultDto
        {
            SearchTerms = ".NET, Software Engineer",
            AiSummary = "Fallback CV summary.",
            Skills = new List<string> { "C#", ".NET" }
        };
    }

    private class GeminiResponse
    {
        [JsonPropertyName("candidates")]
        public List<Candidate>? Candidates { get; set; }
    }

    private class Candidate
    {
        [JsonPropertyName("content")]
        public Content? Content { get; set; }
    }

    private class Content
    {
        [JsonPropertyName("parts")]
        public List<Part>? Parts { get; set; }
    }

    private class Part
    {
        [JsonPropertyName("text")]
        public string? Text { get; set; }
    }
}
