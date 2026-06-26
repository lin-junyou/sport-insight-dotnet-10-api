using SportInsight.Core.DTOs.Dashboard;

namespace SportInsight.Core.Interfaces.Repositories;

public interface IStatsRepository
{
    Task<DashboardStatsDto> GetStatsAsync(CancellationToken cancellationToken = default);
}
