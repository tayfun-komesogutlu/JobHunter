using System.Net.Http.Json;
using System.Text.Json;
using JobHunter.Application.DTOs;
using JobHunter.Application.Interfaces;
using JobHunter.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace JobHunter.Infrastructure.Collectors;

public class ArbeitnowCollector : IJobCollector
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<ArbeitnowCollector> _logger;

    public ArbeitnowCollector(IHttpClientFactory httpClientFactory, ILogger<ArbeitnowCollector> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public JobSource Source => JobSource.Arbeitnow;
    public string Name => "Arbeitnow";

    public bool CanHandle(SearchFilterDto filter)
    {
        return true;
    }

    public bool SupportsCountry(string country)
    {
        // Arbeitnow supports UK, Germany, Netherlands, Belgium, Ireland, Luxembourg, Worldwide (not Türkiye)
        var supported = new[] { "United Kingdom", "Germany", "Netherlands", "Belgium", "Ireland", "Luxembourg", "Worldwide" };
        return supported.Contains(country, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<IReadOnlyList<RawJobDto>> CollectAsync(SearchFilterDto filter, CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient("Arbeitnow");
        var url = "https://www.arbeitnow.com/api/job-board-api";

        try
        {
            var response = await client.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Arbeitnow API returned status {StatusCode}", response.StatusCode);
                return Array.Empty<RawJobDto>();
            }

            var apiResponse = await response.Content.ReadFromJsonAsync<ArbeitnowApiResponse>(cancellationToken: ct);
            if (apiResponse?.Data == null)
            {
                return Array.Empty<RawJobDto>();
            }

            var results = new List<RawJobDto>();
            foreach (var item in apiResponse.Data)
            {
                // Local keyword filtering
                if (!string.IsNullOrWhiteSpace(filter.Keyword))
                {
                    bool match = (item.Title?.Contains(filter.Keyword, StringComparison.OrdinalIgnoreCase) ?? false) ||
                                 (item.Description?.Contains(filter.Keyword, StringComparison.OrdinalIgnoreCase) ?? false) ||
                                 (item.Company_Name?.Contains(filter.Keyword, StringComparison.OrdinalIgnoreCase) ?? false);
                    
                    if (!match) continue;
                }

                var workModel = item.Remote ? WorkModel.Remote : WorkModel.Hybrid;
                
                // Filter by location if specified
                if (!string.IsNullOrWhiteSpace(filter.SelectedLocation) &&
                    !(item.Location?.Contains(filter.SelectedLocation, StringComparison.OrdinalIgnoreCase) ?? false) &&
                    !item.Remote)
                {
                    continue;
                }

                results.Add(new RawJobDto
                {
                    Source = JobSource.Arbeitnow,
                    ExternalUrl = item.Url ?? string.Empty,
                    Title = item.Title ?? string.Empty,
                    Company = item.Company_Name ?? string.Empty,
                    Location = item.Location ?? "Remote",
                    WorkModel = workModel,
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
            _logger.LogError(ex, "Error collecting jobs from Arbeitnow");
            return Array.Empty<RawJobDto>();
        }
    }

    private class ArbeitnowApiResponse
    {
        public List<ArbeitnowJobItem>? Data { get; set; }
    }

    private class ArbeitnowJobItem
    {
        public string? Slug { get; set; }
        public string? Company_Name { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public bool Remote { get; set; }
        public string? Url { get; set; }
        public string? Location { get; set; }
    }
}
