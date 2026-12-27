using JobHunter.Domain.Enums;

namespace JobHunter.Application.DTOs;

public class SearchFilterDto
{
    public int ProfileId { get; set; }
    public string Keyword { get; set; } = string.Empty;
    public string SelectedLocation { get; set; } = string.Empty;
    public List<WorkModel> WorkModels { get; set; } = new();
    public int RequestedCount { get; set; } = 20;
    public string? ModelName { get; set; }
    public bool OnlyDisabilityFriendly { get; set; }
}
