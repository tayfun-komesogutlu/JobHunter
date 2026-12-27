namespace JobHunter.Application.DTOs;

public class CvAnalysisResultDto
{
    public string SearchTerms { get; set; } = string.Empty;
    public string AiSummary { get; set; } = string.Empty;
    public List<string> Skills { get; set; } = new();
}
