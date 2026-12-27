using JobHunter.Domain.Enums;

namespace JobHunter.Domain.Entities;

public class Job
{
    public int Id { get; set; }
    public JobSource Source { get; set; }
    public string ExternalUrl { get; set; } = string.Empty;
    public string ContentHash { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public WorkModel WorkModel { get; set; }
    public string? ContactInfo { get; set; }
    public int MatchScore { get; set; }
    public string? MatchReason { get; set; }
    public JobStatus Status { get; set; } = JobStatus.New;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
