using JobHunter.Domain.Entities;

namespace JobHunter.Application.Interfaces;

public interface IUkSponsorRepository
{
    Task<(IEnumerable<UkSponsor> Items, int TotalCount)> GetPagedAsync(string? search, string? townCity, string? route, int page, int pageSize, CancellationToken ct = default);
    Task<IEnumerable<string>> GetDistinctRoutesAsync(CancellationToken ct = default);
    Task<IEnumerable<string>> GetDistinctCitiesAsync(CancellationToken ct = default);
    Task<HashSet<string>> GetNormalizedSponsorSetAsync(CancellationToken ct = default);
    Task<string?> GetLastSyncTimeAsync(CancellationToken ct = default);
    Task<int> GetTotalCountAsync(CancellationToken ct = default);
    Task<int> UpsertBatchAsync(IEnumerable<UkSponsor> sponsors, CancellationToken ct = default);
}
