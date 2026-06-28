using SportInsight.Core.DTOs.Articles;
using SportInsight.Core.DTOs.Common;
using SportInsight.Core.Entities;
using SportInsight.Core.Enums;

namespace SportInsight.Core.Interfaces.Repositories;

public interface IArticleRepository : IRepository<Article>
{
    /// <summary>Returns the article's status, or null if it does not exist.</summary>
    Task<ArticleStatus?> GetStatusAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<ArticleListItemDto>> GetPagedAsync(
        ArticleQuery query,
        Guid? currentUserId,
        CancellationToken cancellationToken = default
    );
    Task<ArticleDetailDto?> GetDetailBySlugAsync(
        string slug,
        Guid? currentUserId,
        CancellationToken cancellationToken = default,
        bool publishedSiblingsOnly = true
    );
    Task<Article?> GetWithTagsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> SlugExistsAsync(
        string slug,
        string language,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default
    );
    Task<IReadOnlyList<ArticleListItemDto>> GetFeaturedAsync(
        string? language,
        int take,
        CancellationToken cancellationToken = default
    );
    Task IncrementViewCountAsync(Guid id, CancellationToken cancellationToken = default);
}
