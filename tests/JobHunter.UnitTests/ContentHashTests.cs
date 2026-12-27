using FluentAssertions;
using JobHunter.Domain.ValueObjects;
using Xunit;

namespace JobHunter.UnitTests;

public class ContentHashTests
{
    [Fact]
    public void Generate_ShouldProduceSameHash_RegardlessOfCaseAndExtraWhitespace()
    {
        // Arrange
        var company1 = "  Tech Corp  ";
        var title1 = "Software Engineer";

        var company2 = "tech corp";
        var title2 = "SOFTWARE ENGINEER ";

        // Act
        var hash1 = ContentHash.Generate(company1, title1);
        var hash2 = ContentHash.Generate(company2, title2);

        // Assert
        hash1.Should().NotBeNullOrWhiteSpace();
        hash1.Should().Be(hash2);
    }

    [Fact]
    public void Generate_ShouldProduceDifferentHash_ForDifferentJobs()
    {
        // Arrange
        var hash1 = ContentHash.Generate("Tech Corp", "Software Engineer");
        var hash2 = ContentHash.Generate("Other Corp", "Product Manager");

        // Assert
        hash1.Should().NotBe(hash2);
    }
}
