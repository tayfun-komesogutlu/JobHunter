using JobHunter.Application.DTOs;

namespace JobHunter.Application.Interfaces;

public interface IJobCollectorFactory
{
    IEnumerable<IJobCollector> GetCollectorsFor(SearchFilterDto filter);
}
