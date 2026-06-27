using SportInsight.Core.DTOs.Settings;
using SportInsight.Core.Interfaces;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Core.Interfaces.Services;

namespace SportInsight.Service.Services;

public class SettingsService : ISettingsService
{
    private readonly ISiteSettingsRepository _repo;
    private readonly IUnitOfWork _unitOfWork;

    public SettingsService(ISiteSettingsRepository repo, IUnitOfWork unitOfWork)
    {
        _repo = repo;
        _unitOfWork = unitOfWork;
    }

    public async Task<SiteSettingsDto> GetAsync(CancellationToken ct = default)
    {
        var setting = await _repo.GetOrCreateAsync(ct);
        return new SiteSettingsDto(setting.RegistrationOpen);
    }

    public async Task<SiteSettingsDto> UpdateAsync(
        UpdateSiteSettingsRequest req,
        CancellationToken ct = default
    )
    {
        var setting = await _repo.GetOrCreateAsync(ct);
        setting.RegistrationOpen = req.RegistrationOpen;
        setting.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(ct);
        return new SiteSettingsDto(setting.RegistrationOpen);
    }

    public async Task<bool> IsRegistrationOpenAsync(CancellationToken ct = default)
    {
        var setting = await _repo.GetOrCreateAsync(ct);
        return setting.RegistrationOpen;
    }
}
