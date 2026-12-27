using FluentAssertions;
using JobHunter.Application.DTOs;
using JobHunter.Application.Interfaces;
using JobHunter.Application.Services;
using JobHunter.Domain.Entities;
using JobHunter.Domain.Enums;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace JobHunter.UnitTests;

public class JobDiscoveryServiceTests
{
    [Fact]
    public async Task DiscoverAndSaveJobsAsync_ShouldSkipDuplicatesWithoutCallingMatcher()
    {
        // Arrange
        var profile = new Profile { Id = 1, Name = "Test", CvText = "C# developer" };
        var profileRepoMock = new Mock<IProfileRepository>();
        profileRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(profile);

        var collectorMock = new Mock<IJobCollector>();
        collectorMock.Setup(c => c.Source).Returns(JobSource.Arbeitnow);
        collectorMock.Setup(c => c.CanHandle(It.IsAny<SearchFilterDto>())).Returns(true);
        collectorMock.Setup(c => c.CollectAsync(It.IsAny<SearchFilterDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RawJobDto>
            {
                new() { Source = JobSource.Arbeitnow, ExternalUrl = "https://example.com/job1", Title = "Dev", Company = "Comp", Location = "Remote" }
            });

        var factoryMock = new Mock<IJobCollectorFactory>();
        factoryMock.Setup(f => f.GetCollectorsFor(It.IsAny<SearchFilterDto>())).Returns(new[] { collectorMock.Object });

        var jobRepoMock = new Mock<IJobRepository>();
        jobRepoMock.Setup(r => r.ExistsByExternalUrlAsync("https://example.com/job1", It.IsAny<CancellationToken>())).ReturnsAsync(true); // Duplicate!

        var matcherMock = new Mock<IJobMatcher>();
        var searchRunRepoMock = new Mock<ISearchRunRepository>();
        var loggerMock = new Mock<ILogger<JobDiscoveryService>>();

        var service = new JobDiscoveryService(
            factoryMock.Object,
            matcherMock.Object,
            jobRepoMock.Object,
            profileRepoMock.Object,
            searchRunRepoMock.Object,
            loggerMock.Object);

        var filter = new SearchFilterDto { ProfileId = 1, RequestedCount = 10 };

        // Act
        var count = await service.DiscoverAndSaveJobsAsync(filter);

        // Assert
        count.Should().Be(0);
        matcherMock.Verify(m => m.MatchAsync(It.IsAny<string>(), It.IsAny<RawJobDto>(), It.IsAny<SearchFilterDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DiscoverAndSaveJobsAsync_ShouldContinueIfOneCollectorThrowsException()
    {
        // Arrange
        var profile = new Profile { Id = 1, Name = "Test", CvText = "C# developer" };
        var profileRepoMock = new Mock<IProfileRepository>();
        profileRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(profile);

        var failingCollectorMock = new Mock<IJobCollector>();
        failingCollectorMock.Setup(c => c.Source).Returns(JobSource.Remotive);
        failingCollectorMock.Setup(c => c.CanHandle(It.IsAny<SearchFilterDto>())).Returns(true);
        failingCollectorMock.Setup(c => c.CollectAsync(It.IsAny<SearchFilterDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("API Error"));

        var workingCollectorMock = new Mock<IJobCollector>();
        workingCollectorMock.Setup(c => c.Source).Returns(JobSource.Arbeitnow);
        workingCollectorMock.Setup(c => c.CanHandle(It.IsAny<SearchFilterDto>())).Returns(true);
        workingCollectorMock.Setup(c => c.CollectAsync(It.IsAny<SearchFilterDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RawJobDto>
            {
                new() { Source = JobSource.Arbeitnow, ExternalUrl = "https://example.com/job2", Title = "Engineer", Company = "Tech", Location = "Remote" }
            });

        var factoryMock = new Mock<IJobCollectorFactory>();
        factoryMock.Setup(f => f.GetCollectorsFor(It.IsAny<SearchFilterDto>())).Returns(new[] { failingCollectorMock.Object, workingCollectorMock.Object });

        var jobRepoMock = new Mock<IJobRepository>();
        jobRepoMock.Setup(r => r.ExistsByExternalUrlAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        jobRepoMock.Setup(r => r.ExistsByContentHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var matcherMock = new Mock<IJobMatcher>();
        matcherMock.Setup(m => m.MatchAsync(It.IsAny<string>(), It.IsAny<RawJobDto>(), It.IsAny<SearchFilterDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MatchResultDto { MatchScore = 90, MatchReason = "Great match" });

        var searchRunRepoMock = new Mock<ISearchRunRepository>();
        var loggerMock = new Mock<ILogger<JobDiscoveryService>>();

        var service = new JobDiscoveryService(
            factoryMock.Object,
            matcherMock.Object,
            jobRepoMock.Object,
            profileRepoMock.Object,
            searchRunRepoMock.Object,
            loggerMock.Object);

        var filter = new SearchFilterDto { ProfileId = 1, RequestedCount = 10 };

        // Act
        var count = await service.DiscoverAndSaveJobsAsync(filter);

        // Assert
        count.Should().Be(1);
        jobRepoMock.Verify(r => r.AddAsync(It.IsAny<Job>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
