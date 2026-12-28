using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using JobHunter.Application.DTOs;
using JobHunter.Application.Interfaces;
using JobHunter.Domain.Entities;
using JobHunter.Domain.Enums;
using JobHunter.Infrastructure.AI;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

namespace JobHunter.Infrastructure.Services;

public interface ILikedinPostParserService
{
    Task<List<RawJobDto>> ParsePostsAsync(string rawText, int maxCount, Profile profile, string? modelName, CancellationToken ct = default);
}

public class LinkedinPostParserService : ILikedinPostParserService
{
    private readonly HttpClient _httpClient;
    private readonly GeminiOptions _options;
    private readonly ILogger<LinkedinPostParserService> _logger;

    public LinkedinPostParserService(HttpClient httpClient, IOptions<GeminiOptions> options, ILogger<LinkedinPostParserService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<List<RawJobDto>> ParsePostsAsync(string rawText, int maxCount, Profile profile, string? modelName, CancellationToken ct = default)
    {
        var apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? _options.ApiKey;
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new List<RawJobDto>();
        }

        try
        {
            var prompt = $@"
Analyze the following raw LinkedIn posts / feed text containing job openings and extract up to {maxCount} job listings.
For each job, evaluate its match against the following Candidate Profile:
Profile Name: {profile.Name}
Profile Summary: {profile.AiSummary}
Profile Skills: {profile.SkillsJson}
CV Text: {profile.CvText}

Return a JSON array of objects with these exact fields:
- title: Job title.
- company: Company name or recruiter name.
- location: Location or 'Remote'.
- externalUrl: Job URL or LinkedIn post link if present in text (or empty string).
- contactInfo: Email or contact info if present (or null).
- score: Integer from 0 to 100 representing match quality against the profile.
- summary: Short Turkish explanation of why it matches or doesn't match.

Raw LinkedIn Posts Text:
{rawText}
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
                    var parsedList = JsonSerializer.Deserialize<List<ParsedPostDto>>(textResponse, options);
                    if (parsedList != null)
                    {
                        var results = new List<RawJobDto>();
                        foreach (var p in parsedList.Take(maxCount))
                        {
                            results.Add(new RawJobDto
                            {
                                Source = JobSource.LinkedIn,
                                ExternalUrl = string.IsNullOrWhiteSpace(p.ExternalUrl) ? $"https://linkedin.com/feed/update/{Guid.NewGuid()}" : p.ExternalUrl,
                                Title = p.Title ?? "LinkedIn Job Opening",
                                Company = p.Company ?? "LinkedIn Recruiter",
                                Location = p.Location ?? "Remote",
                                WorkModel = WorkModel.Remote,
                                ContactInfo = p.ContactInfo
                            });
                        }
                        return results;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing LinkedIn posts with Gemini");
        }

        return new List<RawJobDto>();
    }

    private class ParsedPostDto
    {
        [JsonPropertyName("title")]
        public string? Title { get; set; }
        [JsonPropertyName("company")]
        public string? Company { get; set; }
        [JsonPropertyName("location")]
        public string? Location { get; set; }
        [JsonPropertyName("externalUrl")]
        public string? ExternalUrl { get; set; }
        [JsonPropertyName("contactInfo")]
        public string? ContactInfo { get; set; }
        [JsonPropertyName("score")]
        public int Score { get; set; }
        [JsonPropertyName("summary")]
        public string? Summary { get; set; }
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
