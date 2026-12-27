namespace JobHunter.Application.DTOs;

public class MatchResultDto
{
    public int MatchScore { get; set; }
    public string MatchReason { get; set; } = string.Empty;
}
