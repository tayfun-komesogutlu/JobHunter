using JobHunter.Application.DTOs;
using JobHunter.Application.Interfaces;

namespace JobHunter.Application.Services;

public class JobCollectorFactory : IJobCollectorFactory
{
    private readonly IEnumerable<IJobCollector> _collectors;

    public JobCollectorFactory(IEnumerable<IJobCollector> collectors)
    {
        _collectors = collectors ?? throw new ArgumentNullException(nameof(collectors));
    }

    public IEnumerable<IJobCollector> GetCollectorsFor(SearchFilterDto filter)
    {
        return _collectors.Where(c => c.CanHandle(filter) && c.SupportsCountry(filter.SelectedLocation));
    }
}
