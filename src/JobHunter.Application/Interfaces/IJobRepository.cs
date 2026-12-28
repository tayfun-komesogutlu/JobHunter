using JobHunter.Domain.Entities;
using JobHunter.Domain.Enums;

namespace JobHunter.Application.Interfaces;

public interface IJobRepository
{
    Task<bool> ExistsByExternalUrlAsync(string externalUrl, CancellationToken ct = default);
    Task<bool> ExistsByContentHashAsync(string contentHash, CancellationToken ct = default);
    Task<int> AddAsync(Job job, CancellationToken ct = default);
    Task<Job?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IEnumerable<Job>> GetAllAsync(CancellationToken ct = default);
    Task<IEnumerable<Job>> GetByStatusAsync(JobStatus status, CancellationToken ct = default);
    Task<IEnumerable<string>> GetHandledUrlsAsync(CancellationToken ct = default);
    Task UpdateStatusAsync(int id, JobStatus status, CancellationToken ct = default);
}
