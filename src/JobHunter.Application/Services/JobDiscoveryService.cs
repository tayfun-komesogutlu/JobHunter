using System.Text.Json;
using JobHunter.Application.DTOs;
using JobHunter.Application.Interfaces;
using JobHunter.Domain.Entities;
using JobHunter.Domain.Enums;
using JobHunter.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace JobHunter.Application.Services;

public class JobDiscoveryService
{
    private readonly IJobCollectorFactory _collectorFactory;
    private readonly IJobMatcher _jobMatcher;
    private readonly IJobRepository _jobRepository;
    private readonly IProfileRepository _profileRepository;
    private readonly ISearchRunRepository _searchRunRepository;
    private readonly ILogger<JobDiscoveryService> _logger;

    public JobDiscoveryService(
        IJobCollectorFactory collectorFactory,
        IJobMatcher jobMatcher,
        IJobRepository jobRepository,
        IProfileRepository profileRepository,
        ISearchRunRepository searchRunRepository,
        ILogger<JobDiscoveryService> logger)
    {
        _collectorFactory = collectorFactory;
        _jobMatcher = jobMatcher;
        _jobRepository = jobRepository;
        _profileRepository = profileRepository;
        _searchRunRepository = searchRunRepository;
        _logger = logger;
    }

    public async Task<int> DiscoverAndSaveJobsAsync(SearchFilterDto filter, CancellationToken ct = default)
    {
        var profile = await _profileRepository.GetByIdAsync(filter.ProfileId, ct);
        if (profile == null)
        {
            _logger.LogWarning("Profile with ID {ProfileId} not found.", filter.ProfileId);
            throw new InvalidOperationException($"Profile with ID {filter.ProfileId} not found.");
        }

        var collectors = _collectorFactory.GetCollectorsFor(filter).ToList();
        if (!collectors.Any())
        {
            _logger.LogWarning("No collectors found for the given filter.");
            return 0;
        }

        int newJobsFound = 0;

        foreach (var collector in collectors)
        {
            IReadOnlyList<RawJobDto> rawJobs = Array.Empty<RawJobDto>();
            try
            {
                rawJobs = await collector.CollectAsync(filter, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while collecting jobs from source {Source}", collector.Source);
                continue; // Continue with other collectors even if one fails
            }

            foreach (var rawJob in rawJobs)
            {
                if (string.IsNullOrWhiteSpace(rawJob.ExternalUrl) || string.IsNullOrWhiteSpace(rawJob.Title) || string.IsNullOrWhiteSpace(rawJob.Company))
                {
                    continue;
                }

                // Check duplicate by ExternalUrl
                if (!string.IsNullOrWhiteSpace(rawJob.ExternalUrl) && await _jobRepository.ExistsByExternalUrlAsync(rawJob.ExternalUrl, ct))
                {
                    continue;
                }

                // Check duplicate by ContentHash
                var contentHash = ContentHash.Generate(rawJob.Company, rawJob.Title);
                if (await _jobRepository.ExistsByContentHashAsync(contentHash, ct))
                {
                    continue;
                }

                // Match with CV
                MatchResultDto matchResult;
                try
                {
                    matchResult = await _jobMatcher.MatchAsync(profile.CvText, rawJob, filter, ct);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error matching job title '{Title}' at '{Company}'", rawJob.Title, rawJob.Company);
                    matchResult = new MatchResultDto { MatchScore = 0, MatchReason = "Matching failed due to error." };
                }

                var job = new Job
                {
                    Source = rawJob.Source,
                    ExternalUrl = rawJob.ExternalUrl,
                    ContentHash = contentHash,
                    Title = rawJob.Title,
                    Company = rawJob.Company,
                    Location = rawJob.Location,
                    WorkModel = rawJob.WorkModel,
                    ContactInfo = rawJob.ContactInfo,
                    MatchScore = matchResult.MatchScore,
                    MatchReason = matchResult.MatchReason,
                    Status = JobStatus.New,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await _jobRepository.AddAsync(job, ct);
                newJobsFound++;

                if (newJobsFound >= filter.RequestedCount)
                {
                    break;
                }
            }

            if (newJobsFound >= filter.RequestedCount)
            {
                break;
            }
        }

        // Save SearchRun
        var searchRun = new SearchRun
        {
            ProfileId = filter.ProfileId,
            SelectedLocation = filter.SelectedLocation,
            WorkModelsJson = JsonSerializer.Serialize(filter.WorkModels),
            RequestedCount = filter.RequestedCount,
            NewJobsFound = newJobsFound,
            RunAt = DateTime.UtcNow
        };

        await _searchRunRepository.AddAsync(searchRun, ct);

        _logger.LogInformation("Job discovery completed. Found {Count} new jobs.", newJobsFound);
        return newJobsFound;
    }
}
