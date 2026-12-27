using System.Net.Http.Json;
using System.Text.Json.Serialization;
using JobHunter.Application.DTOs;
using JobHunter.Application.Interfaces;
using JobHunter.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace JobHunter.Infrastructure.Collectors;

public class HimalayasJobCollector : IJobCollector
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<HimalayasJobCollector> _logger;

    public HimalayasJobCollector(IHttpClientFactory httpClientFactory, ILogger<HimalayasJobCollector> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public JobSource Source => JobSource.Remotive;
    public string Name => "Himalayas";

    public bool CanHandle(SearchFilterDto filter) => true;

    public bool SupportsCountry(string country) => true;

    public async Task<IReadOnlyList<RawJobDto>> CollectAsync(SearchFilterDto filter, CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient("Himalayas");
        var url = "https://himalayas.app/jobs/api?limit=20";

        try
        {
            var response = await client.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Himalayas API returned status {StatusCode}", response.StatusCode);
                return Array.Empty<RawJobDto>();
            }

            var apiResponse = await response.Content.ReadFromJsonAsync<HimalayasApiResponse>(cancellationToken: ct);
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
                    ExternalUrl = job.ApplicationLink ?? string.Empty,
                    Title = job.Title ?? string.Empty,
                    Company = job.CompanyName ?? string.Empty,
                    Location = job.LocationRestrictions != null && job.LocationRestrictions.Count > 0 ? string.Join(", ", job.LocationRestrictions) : "Remote",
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
            _logger.LogError(ex, "Error collecting jobs from Himalayas");
            return Array.Empty<RawJobDto>();
        }
    }

    private class HimalayasApiResponse
    {
        [JsonPropertyName("jobs")]
        public List<HimalayasJob>? Jobs { get; set; }
    }

    private class HimalayasJob
    {
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("companyName")]
        public string? CompanyName { get; set; }

        [JsonPropertyName("applicationLink")]
        public string? ApplicationLink { get; set; }

        [JsonPropertyName("locationRestrictions")]
        public List<string>? LocationRestrictions { get; set; }
    }
}
