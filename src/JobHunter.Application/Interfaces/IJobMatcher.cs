using JobHunter.Application.DTOs;

namespace JobHunter.Application.Interfaces;

public interface IJobMatcher
{
    Task<MatchResultDto> MatchAsync(string cvText, RawJobDto job, SearchFilterDto filter, CancellationToken ct);
}
