using SportInsight.Core.DTOs.Settings;

namespace SportInsight.Core.Interfaces.Services;

public interface ISettingsService
{
    Task<SiteSettingsDto> GetAsync(CancellationToken ct = default);
    Task<SiteSettingsDto> UpdateAsync(
        UpdateSiteSettingsRequest req,
        CancellationToken ct = default
    );
    Task<bool> IsRegistrationOpenAsync(CancellationToken ct = default);
}
