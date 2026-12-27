using System.Net.Http.Json;
using System.Text.Json.Serialization;
using JobHunter.Application.DTOs;
using JobHunter.Application.Interfaces;
using JobHunter.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace JobHunter.Infrastructure.Collectors;

public class JobicyJobCollector : IJobCollector
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<JobicyJobCollector> _logger;

    public JobicyJobCollector(IHttpClientFactory httpClientFactory, ILogger<JobicyJobCollector> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public JobSource Source => JobSource.Remotive; // mapping to available enum source or similar
    public string Name => "Jobicy";

    public bool CanHandle(SearchFilterDto filter) => true;

    public bool SupportsCountry(string country) => true;

    public async Task<IReadOnlyList<RawJobDto>> CollectAsync(SearchFilterDto filter, CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient("Jobicy");
        var url = "https://jobicy.com/api/v2/remote-jobs?count=50";
        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            url += $"&tag={Uri.EscapeDataString(filter.Keyword)}";
        }

        try
        {
            var response = await client.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Jobicy API returned status {StatusCode}", response.StatusCode);
                return Array.Empty<RawJobDto>();
            }

            var apiResponse = await response.Content.ReadFromJsonAsync<JobicyApiResponse>(cancellationToken: ct);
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
                    Location = job.JobGeo ?? "Remote",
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
            _logger.LogError(ex, "Error collecting jobs from Jobicy");
            return Array.Empty<RawJobDto>();
        }
    }

    private class JobicyApiResponse
    {
        [JsonPropertyName("jobs")]
        public List<JobicyJob>? Jobs { get; set; }
    }

    private class JobicyJob
    {
        [JsonPropertyName("url")]
        public string? Url { get; set; }

        [JsonPropertyName("jobTitle")]
        public string? Title { get; set; }

        [JsonPropertyName("companyName")]
        public string? CompanyName { get; set; }

        [JsonPropertyName("jobGeo")]
        public string? JobGeo { get; set; }
    }
}
