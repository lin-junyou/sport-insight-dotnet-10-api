using SportInsight.Core.Entities;

namespace SportInsight.Core.Interfaces.Repositories;

public interface IArticleLikeRepository : IRepository<ArticleLike>
{
    Task<ArticleLike?> GetAsync(
        Guid articleId,
        Guid userId,
        CancellationToken cancellationToken = default
    );
    Task<int> CountForArticleAsync(Guid articleId, CancellationToken cancellationToken = default);
}
