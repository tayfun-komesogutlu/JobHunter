using JobHunter.Domain.Enums;

namespace JobHunter.Application.DTOs;

public class RawJobDto
{
    public JobSource Source { get; set; }
    public string ExternalUrl { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public WorkModel WorkModel { get; set; }
    public string? ContactInfo { get; set; }
}
