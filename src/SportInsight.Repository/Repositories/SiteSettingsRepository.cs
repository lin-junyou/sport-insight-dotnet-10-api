using Microsoft.EntityFrameworkCore;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Repository.Data;

namespace SportInsight.Repository.Repositories;

public class SiteSettingsRepository : ISiteSettingsRepository
{
    private readonly AppDbContext _db;

    public SiteSettingsRepository(AppDbContext db) => _db = db;

    public async Task<SiteSetting> GetOrCreateAsync(CancellationToken ct = default)
    {
        var setting = await _db.SiteSettings.FirstOrDefaultAsync(ct);
        if (setting is not null)
            return setting;

        setting = new SiteSetting { Id = Guid.NewGuid() };
        await _db.SiteSettings.AddAsync(setting, ct);
        await _db.SaveChangesAsync(ct);
        return setting;
    }
}
