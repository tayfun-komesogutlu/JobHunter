namespace JobHunter.Domain.Entities;

public class SearchRun
{
    public int Id { get; set; }
    public int ProfileId { get; set; }
    public string SelectedLocation { get; set; } = string.Empty;
    public string WorkModelsJson { get; set; } = string.Empty;
    public int RequestedCount { get; set; }
    public int NewJobsFound { get; set; }
    public DateTime RunAt { get; set; } = DateTime.UtcNow;
}
