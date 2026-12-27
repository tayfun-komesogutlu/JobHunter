using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using JobHunter.Application.DTOs;
using JobHunter.Application.Interfaces;
using JobHunter.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace JobHunter.Infrastructure.Collectors;

public class RemoteOkJobCollector : IJobCollector
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<RemoteOkJobCollector> _logger;

    public RemoteOkJobCollector(IHttpClientFactory httpClientFactory, ILogger<RemoteOkJobCollector> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public JobSource Source => JobSource.Remotive;
    public string Name => "RemoteOk";

    public bool CanHandle(SearchFilterDto filter) => true;

    public bool SupportsCountry(string country) => true;

    public async Task<IReadOnlyList<RawJobDto>> CollectAsync(SearchFilterDto filter, CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient("RemoteOk");
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
        var url = "https://remoteok.com/api";

        try
        {
            var response = await client.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("RemoteOk API returned status {StatusCode}", response.StatusCode);
                return Array.Empty<RawJobDto>();
            }

            var jsonArray = await response.Content.ReadFromJsonAsync<JsonElement[]>(cancellationToken: ct);
            if (jsonArray == null || jsonArray.Length <= 1)
            {
                return Array.Empty<RawJobDto>();
            }

            var results = new List<RawJobDto>();
            // Skip first element (metadata)
            for (int i = 1; i < jsonArray.Length; i++)
            {
                var item = jsonArray[i];
                if (item.ValueKind != JsonValueKind.Object) continue;

                string position = item.TryGetProperty("position", out var posProp) ? posProp.GetString() ?? string.Empty : string.Empty;
                string company = item.TryGetProperty("company", out var compProp) ? compProp.GetString() ?? string.Empty : string.Empty;
                string location = item.TryGetProperty("location", out var locProp) ? locProp.GetString() ?? string.Empty : "Remote";
                string jobUrl = item.TryGetProperty("url", out var urlProp) ? urlProp.GetString() ?? string.Empty : string.Empty;

                if (string.IsNullOrWhiteSpace(position) || string.IsNullOrWhiteSpace(company))
                {
                    continue;
                }

                results.Add(new RawJobDto
                {
                    Source = JobSource.Remotive,
                    ExternalUrl = jobUrl,
                    Title = position,
                    Company = company,
                    Location = location,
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
            _logger.LogError(ex, "Error collecting jobs from RemoteOk");
            return Array.Empty<RawJobDto>();
        }
    }
}
