using JobHunter.Application.DTOs;
using JobHunter.Domain.Enums;

namespace JobHunter.Application.Interfaces;

public interface IJobCollector
{
    JobSource Source { get; }
    bool CanHandle(SearchFilterDto filter);
    Task<IReadOnlyList<RawJobDto>> CollectAsync(SearchFilterDto filter, CancellationToken ct);
}
