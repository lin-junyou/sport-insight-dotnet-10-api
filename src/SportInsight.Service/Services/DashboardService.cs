using SportInsight.Core.DTOs.Dashboard;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Core.Interfaces.Services;

namespace SportInsight.Service.Services;

public class DashboardService : IDashboardService
{
    private readonly IStatsRepository _stats;

    public DashboardService(IStatsRepository stats) => _stats = stats;

    public Task<DashboardStatsDto> GetStatsAsync(CancellationToken cancellationToken = default) =>
        _stats.GetStatsAsync(cancellationToken);
}
