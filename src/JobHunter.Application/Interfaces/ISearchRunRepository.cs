using JobHunter.Domain.Entities;

namespace JobHunter.Application.Interfaces;

public interface ISearchRunRepository
{
    Task<int> AddAsync(SearchRun searchRun, CancellationToken ct = default);
    Task<IEnumerable<SearchRun>> GetRecentAsync(int limit = 10, CancellationToken ct = default);
}
