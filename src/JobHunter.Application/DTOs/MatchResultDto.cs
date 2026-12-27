namespace JobHunter.Application.DTOs;

public class MatchResultDto
{
    public int Score { get; set; }
    public string Summary { get; set; } = string.Empty;
    public List<string> MissingSkills { get; set; } = new();
    public List<string> MatchingSkills { get; set; } = new();
}
