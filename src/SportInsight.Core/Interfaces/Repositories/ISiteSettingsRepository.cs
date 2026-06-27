using SportInsight.Core.Entities;

namespace SportInsight.Core.Interfaces.Repositories;

public interface ISiteSettingsRepository
{
    Task<SiteSetting> GetOrCreateAsync(CancellationToken ct = default);
}
