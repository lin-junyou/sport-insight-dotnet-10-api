using SportInsight.Core.Common;
using SportInsight.Core.DTOs.Articles;
using SportInsight.Core.DTOs.Common;

namespace SportInsight.Core.Interfaces.Services;

public interface IArticleService
{
    Task<PagedResult<ArticleListItemDto>> GetPagedAsync(
        ArticleQuery query,
        CancellationToken cancellationToken = default
    );
    Task<IReadOnlyList<ArticleListItemDto>> GetFeaturedAsync(
        string? language,
        int take,
        CancellationToken cancellationToken = default
    );
    Task<Result<ArticleDetailDto>> GetBySlugAsync(
        string slug,
        bool trackView,
        CancellationToken cancellationToken = default
    );
    Task<Result<ArticleDetailDto>> GetForEditAsync(
        Guid id,
        CancellationToken cancellationToken = default
    );
    Task<Result<ArticleDetailDto>> CreateAsync(
        CreateArticleRequest request,
        Guid authorId,
        CancellationToken cancellationToken = default
    );
    Task<Result<ArticleDetailDto>> UpdateAsync(
        Guid id,
        UpdateArticleRequest request,
        CancellationToken cancellationToken = default
    );
    Task<Result> SetFeaturedAsync(
        Guid id,
        bool isFeatured,
        CancellationToken cancellationToken = default
    );
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
