using JobHunter.Domain.Entities;

namespace JobHunter.Application.Interfaces;

public interface IProfileRepository
{
    Task<Profile?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IEnumerable<Profile>> GetAllAsync(CancellationToken ct = default);
    Task<int> AddAsync(Profile profile, CancellationToken ct = default);
    Task UpdateAsync(Profile profile, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
