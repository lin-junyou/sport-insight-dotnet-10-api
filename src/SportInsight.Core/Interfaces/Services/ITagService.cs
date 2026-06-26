using SportInsight.Core.Common;
using SportInsight.Core.DTOs.Tags;

namespace SportInsight.Core.Interfaces.Services;

public interface ITagService
{
    Task<IReadOnlyList<TagListItemDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TagListItemDto>> GetPopularAsync(
        int take,
        CancellationToken cancellationToken = default
    );
    Task<Result<TagListItemDto>> CreateAsync(
        CreateTagRequest request,
        CancellationToken cancellationToken = default
    );
    Task<Result<TagListItemDto>> UpdateAsync(
        Guid id,
        UpdateTagRequest request,
        CancellationToken cancellationToken = default
    );
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
