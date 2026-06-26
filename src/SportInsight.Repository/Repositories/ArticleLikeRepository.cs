using Microsoft.EntityFrameworkCore;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Repository.Data;

namespace SportInsight.Repository.Repositories;

public class ArticleLikeRepository : Repository<ArticleLike>, IArticleLikeRepository
{
    public ArticleLikeRepository(AppDbContext db)
        : base(db) { }

    public async Task<ArticleLike?> GetAsync(
        Guid articleId,
        Guid userId,
        CancellationToken cancellationToken = default
    ) =>
        await Set.FirstOrDefaultAsync(
            l => l.ArticleId == articleId && l.UserId == userId,
            cancellationToken
        );

    public async Task<int> CountForArticleAsync(
        Guid articleId,
        CancellationToken cancellationToken = default
    ) => await Set.CountAsync(l => l.ArticleId == articleId, cancellationToken);
}
