using JobHunter.Domain.Enums;

namespace JobHunter.Application.DTOs;

public class SearchFilterDto
{
    public int ProfileId { get; set; }
    public string SelectedLocation { get; set; } = string.Empty;
    public List<WorkModel> WorkModels { get; set; } = new();
    public int RequestedCount { get; set; } = 20;
}
