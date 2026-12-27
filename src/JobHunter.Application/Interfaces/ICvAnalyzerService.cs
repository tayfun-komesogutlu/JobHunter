using JobHunter.Application.DTOs;

namespace JobHunter.Application.Interfaces;

public interface ICvAnalyzerService
{
    Task<CvAnalysisResultDto> AnalyzeCvAsync(string cvText, string? modelName = null, CancellationToken ct = default);
}
