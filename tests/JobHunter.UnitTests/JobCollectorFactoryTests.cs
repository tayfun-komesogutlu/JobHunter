using FluentAssertions;
using JobHunter.Application.DTOs;
using JobHunter.Application.Interfaces;
using JobHunter.Application.Services;
using JobHunter.Domain.Enums;
using Moq;
using Xunit;

namespace JobHunter.UnitTests;

public class JobCollectorFactoryTests
{
    [Fact]
    public void GetCollectorsFor_ShouldReturnOnlyCollectorsThatCanHandleFilter()
    {
        // Arrange
        var collector1Mock = new Mock<IJobCollector>();
        collector1Mock.Setup(c => c.Source).Returns(JobSource.Arbeitnow);
        collector1Mock.Setup(c => c.CanHandle(It.IsAny<SearchFilterDto>())).Returns(true);
        collector1Mock.Setup(c => c.SupportsCountry(It.IsAny<string>())).Returns(true);

        var collector2Mock = new Mock<IJobCollector>();
        collector2Mock.Setup(c => c.Source).Returns(JobSource.Remotive);
        collector2Mock.Setup(c => c.CanHandle(It.IsAny<SearchFilterDto>())).Returns(false);
        collector2Mock.Setup(c => c.SupportsCountry(It.IsAny<string>())).Returns(true);

        var factory = new JobCollectorFactory(new[] { collector1Mock.Object, collector2Mock.Object });
        var filter = new SearchFilterDto();

        // Act
        var result = factory.GetCollectorsFor(filter).ToList();

        // Assert
        result.Should().HaveCount(1);
        result.First().Source.Should().Be(JobSource.Arbeitnow);
    }
}
