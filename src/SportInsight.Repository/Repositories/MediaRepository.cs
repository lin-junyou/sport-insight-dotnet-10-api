using Microsoft.EntityFrameworkCore;
using SportInsight.Core.DTOs.Common;
using SportInsight.Core.DTOs.Media;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Repository.Data;

namespace SportInsight.Repository.Repositories;

public class MediaRepository : Repository<MediaFile>, IMediaRepository
{
    public MediaRepository(AppDbContext db)
        : base(db) { }

    public async Task<PagedResult<MediaFileDto>> GetPagedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default
    )
    {
        var total = await Set.CountAsync(cancellationToken);
        var items = await Set.AsNoTracking()
            .OrderByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            // Url carries the raw StorageKey here; the service resolves it to an absolute URL.
            .Select(m => new MediaFileDto(
                m.Id,
                m.FileName,
                m.StorageKey,
                m.ContentType,
                m.Size,
                m.CreatedAt
            ))
            .ToListAsync(cancellationToken);

        return new PagedResult<MediaFileDto>(items, page, pageSize, total);
    }
}
