namespace JobHunter.Domain.Entities;

public class Profile
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CvText { get; set; } = string.Empty;
    public string? ExtractedKeywordsJson { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
