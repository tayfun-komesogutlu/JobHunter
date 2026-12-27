using System.Net.Http.Json;
using System.Text.Json.Serialization;
using JobHunter.Application.DTOs;
using JobHunter.Application.Interfaces;
using JobHunter.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace JobHunter.Infrastructure.Collectors;

public class RemotiveCollector : IJobCollector
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<RemotiveCollector> _logger;

    public RemotiveCollector(IHttpClientFactory httpClientFactory, ILogger<RemotiveCollector> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public JobSource Source => JobSource.Remotive;
    public string Name => "Remotive";

    public bool CanHandle(SearchFilterDto filter)
    {
        return true;
    }

    public bool SupportsCountry(string country)
    {
        // Remotive supports Worldwide, Türkiye and Europe/UK
        return true;
    }

    public async Task<IReadOnlyList<RawJobDto>> CollectAsync(SearchFilterDto filter, CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient("Remotive");
        var url = "https://remotive.com/api/remote-jobs";
        
        var queryParams = new List<string>();
        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            queryParams.Add($"search={Uri.EscapeDataString(filter.Keyword)}");
        }
        
        // Remotive is primarily for remote jobs, but we can filter if needed.
        // The API itself returns remote jobs by default.

        if (queryParams.Count > 0)
        {
            url += "?" + string.Join("&", queryParams);
        }

        try
        {
            var response = await client.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Remotive API returned status {StatusCode}", response.StatusCode);
                return Array.Empty<RawJobDto>();
            }

            var apiResponse = await response.Content.ReadFromJsonAsync<RemotiveApiResponse>(cancellationToken: ct);
            if (apiResponse?.Jobs == null)
            {
                return Array.Empty<RawJobDto>();
            }

            var results = new List<RawJobDto>();
            foreach (var job in apiResponse.Jobs)
            {
                results.Add(new RawJobDto
                {
                    Source = JobSource.Remotive,
                    ExternalUrl = job.Url ?? string.Empty,
                    Title = job.Title ?? string.Empty,
                    Company = job.CompanyName ?? string.Empty,
                    Location = job.CandidateRequiredLocation ?? "Remote",
                    WorkModel = WorkModel.Remote,
                    ContactInfo = null
                });

                if (results.Count >= filter.RequestedCount)
                {
                    break;
                }
            }

            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error collecting jobs from Remotive");
            return Array.Empty<RawJobDto>();
        }
    }

    private class RemotiveApiResponse
    {
        [JsonPropertyName("jobs")]
        public List<RemotiveJob>? Jobs { get; set; }
    }

    private class RemotiveJob
    {
        [JsonPropertyName("url")]
        public string? Url { get; set; }
        
        [JsonPropertyName("title")]
        public string? Title { get; set; }
        
        [JsonPropertyName("company_name")]
        public string? CompanyName { get; set; }
        
        [JsonPropertyName("candidate_required_location")]
        public string? CandidateRequiredLocation { get; set; }
        
        [JsonPropertyName("job_type")]
        public string? JobType { get; set; }
    }
}
