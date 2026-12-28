using System.Text.RegularExpressions;
using JobHunter.Application.Interfaces;
using JobHunter.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace JobHunter.Infrastructure.Services;

public class UkSponsorSyncService
{
    private readonly HttpClient _httpClient;
    private readonly IUkSponsorRepository _sponsorRepository;
    private readonly ILogger<UkSponsorSyncService> _logger;

    private const string GovUkPageUrl = "https://www.gov.uk/government/publications/register-of-licensed-sponsors-workers";

    public UkSponsorSyncService(HttpClient httpClient, IUkSponsorRepository sponsorRepository, ILogger<UkSponsorSyncService> logger)
    {
        _httpClient = httpClient;
        _sponsorRepository = sponsorRepository;
        _logger = logger;
    }

    public async Task<(bool Success, int AddedCount, int TotalCount, string Message)> SyncFromGovUkAsync(CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation("Fetching GOV.UK sponsor register page...");
            var htmlResponse = await _httpClient.GetStringAsync(GovUkPageUrl, ct);

            // Find CSV download link using Regex
            var match = Regex.Match(htmlResponse, @"href=""(?<url>https://assets\.publishing\.service\.gov\.uk/[^""'\s]+\.csv)""", RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                // Fallback search pattern
                match = Regex.Match(htmlResponse, @"href=""(?<url>[^""'\s]+\.csv)""", RegexOptions.IgnoreCase);
            }

            if (!match.Success)
            {
                return (false, 0, 0, "Could not find the CSV download link on the GOV.UK page.");
            }

            var csvUrl = match.Groups["url"].Value;
            if (!csvUrl.StartsWith("http"))
            {
                csvUrl = "https://www.gov.uk" + csvUrl;
            }

            _logger.LogInformation("Downloading CSV from {CsvUrl}...", csvUrl);
            var csvBytes = await _httpClient.GetByteArrayAsync(csvUrl, ct);
            using var stream = new MemoryStream(csvBytes);
            using var reader = new StreamReader(stream);

            var sponsors = new List<UkSponsor>();
            bool isHeader = true;

            while (await reader.ReadLineAsync() is { } line)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var fields = ParseCsvLine(line);
                if (isHeader)
                {
                    // Check if it's header row
                    if (fields.Count > 0 && fields[0].Contains("Organisation", StringComparison.OrdinalIgnoreCase))
                    {
                        isHeader = false;
                        continue;
                    }
                    isHeader = false; // if no header match, treat first row as data
                }

                if (fields.Count == 0 || string.IsNullOrWhiteSpace(fields[0])) continue;

                var orgName = fields[0];
                var townCity = fields.Count > 1 ? fields[1] : null;
                var county = fields.Count > 2 ? fields[2] : null;
                var typeRating = fields.Count > 3 ? fields[3] : null;
                var route = fields.Count > 4 ? fields[4] : null;

                sponsors.Add(new UkSponsor
                {
                    OrganisationName = orgName,
                    NormalizedName = UkSponsor.NormalizeCompanyName(orgName),
                    TownCity = string.IsNullOrWhiteSpace(townCity) ? null : townCity,
                    County = string.IsNullOrWhiteSpace(county) ? null : county,
                    TypeRating = string.IsNullOrWhiteSpace(typeRating) ? null : typeRating,
                    Route = string.IsNullOrWhiteSpace(route) ? null : route,
                    LastUpdatedUtc = DateTime.UtcNow.ToString("O")
                });
            }

            if (sponsors.Count == 0)
            {
                return (false, 0, await _sponsorRepository.GetTotalCountAsync(ct), "CSV file was downloaded but no valid sponsor records were found.");
            }

            _logger.LogInformation("Upserting {Count} sponsors into database...", sponsors.Count);
            var addedCount = await _sponsorRepository.UpsertBatchAsync(sponsors, ct);
            var totalCount = await _sponsorRepository.GetTotalCountAsync(ct);

            return (true, addedCount, totalCount, $"Sync complete: {addedCount} new sponsors added. Total sponsors: {totalCount}.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error syncing UK sponsors from GOV.UK");
            return (false, 0, 0, $"Sync failed: {ex.Message}");
        }
    }

    private static List<string> ParseCsvLine(string line)
    {
        var fields = new List<string>();
        bool inQuotes = false;
        var currentField = new System.Text.StringBuilder();

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    currentField.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                fields.Add(currentField.ToString().Trim());
                currentField.Clear();
            }
            else
            {
                currentField.Append(c);
            }
        }
        fields.Add(currentField.ToString().Trim());
        return fields;
    }
}
