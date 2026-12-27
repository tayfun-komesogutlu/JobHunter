using JobHunter.Application.DTOs;
using JobHunter.Domain.Enums;

namespace JobHunter.Application.Interfaces;

public interface IJobCollector
{
    JobSource Source { get; }
    string Name { get; }
    bool CanHandle(SearchFilterDto filter);
    bool SupportsCountry(string country);
    Task<IReadOnlyList<RawJobDto>> CollectAsync(SearchFilterDto filter, CancellationToken ct);
}
