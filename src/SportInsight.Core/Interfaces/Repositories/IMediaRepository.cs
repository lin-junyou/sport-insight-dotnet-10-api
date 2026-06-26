using SportInsight.Core.DTOs.Common;
using SportInsight.Core.DTOs.Media;
using SportInsight.Core.Entities;

namespace SportInsight.Core.Interfaces.Repositories;

public interface IMediaRepository : IRepository<MediaFile>
{
    Task<PagedResult<MediaFileDto>> GetPagedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default
    );
}
