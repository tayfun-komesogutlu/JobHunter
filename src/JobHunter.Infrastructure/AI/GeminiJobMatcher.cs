using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using JobHunter.Application.DTOs;
using JobHunter.Application.Interfaces;
using JobHunter.Infrastructure.AI;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

namespace JobHunter.Infrastructure.AI;

public class GeminiJobMatcher : IJobMatcher
{
    private readonly HttpClient _httpClient;
    private readonly GeminiOptions _options;
    private readonly ILogger<GeminiJobMatcher> _logger;

    public GeminiJobMatcher(HttpClient httpClient, IOptions<GeminiOptions> options, ILogger<GeminiJobMatcher> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<MatchResultDto> MatchAsync(string cvText, RawJobDto job, SearchFilterDto filter, CancellationToken ct)
    {
        var apiKey = _options.ApiKey;
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new MatchResultDto { Score = 0, Summary = "API Key is missing." };
        }

        try
        {
            var disabilityInstruction = filter.OnlyDisabilityFriendly 
                ? "CRITICAL REQUIREMENT: This search specifically requires jobs that are disability-friendly or for disability quotas ('engelli kadrosu', 'disability friendly'). Check if the job posting explicitly mentions disability quotas or accessibility support. If it does not, give a very low score (0-20) and note that it is not disability-friendly."
                : "";

            var prompt = $@"
Analyze the match between the following CV and Job Posting.
{disabilityInstruction}
Return a JSON object with these fields:
- score: An integer from 0 to 100 representing the match quality.
- summary: A brief explanation of the match.
- matchingSkills: A list of skills from the CV that match the job requirements.
- missingSkills: A list of key skills required by the job but missing or not prominent in the CV.

CV Content:
{cvText}

Job Posting:
Title: {job.Title}
Company: {job.Company}
Location: {job.Location}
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

            var modelToUse = !string.IsNullOrWhiteSpace(filter.ModelName) ? filter.ModelName : _options.Model;
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{modelToUse}:generateContent?key={apiKey}";
            var response = await _httpClient.PostAsJsonAsync(url, requestBody, ct);
            
            if (response.IsSuccessStatusCode)
            {
                var jsonResponse = await response.Content.ReadFromJsonAsync<GeminiResponse>(cancellationToken: ct);
                var textResponse = jsonResponse?.Candidates?[0].Content?.Parts?[0].Text;

                if (!string.IsNullOrWhiteSpace(textResponse))
                {
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var result = JsonSerializer.Deserialize<MatchResultDto>(textResponse, options);
                    return result ?? new MatchResultDto { Score = 0, Summary = "Failed to parse AI response." };
                }
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning("Gemini API error: {Error}", error);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during Gemini job matching");
        }

        return new MatchResultDto
        {
            Score = 50,
            Summary = "Heuristic fallback: AI matching failed.",
            MatchingSkills = new List<string> { "General experience" },
            MissingSkills = new List<string> { "Specific skills check failed" }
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
