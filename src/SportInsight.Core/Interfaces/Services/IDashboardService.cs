using SportInsight.Core.DTOs.Dashboard;

namespace SportInsight.Core.Interfaces.Services;

public interface IDashboardService
{
    Task<DashboardStatsDto> GetStatsAsync(CancellationToken cancellationToken = default);
}
