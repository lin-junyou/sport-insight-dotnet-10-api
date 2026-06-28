using Microsoft.EntityFrameworkCore;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Repository.Data;

namespace SportInsight.Repository.Repositories;

public class AnonymousLikeRepository : Repository<AnonymousLike>, IAnonymousLikeRepository
{
    public AnonymousLikeRepository(AppDbContext db)
        : base(db) { }

    public async Task<AnonymousLike?> GetAsync(
        Guid articleId,
        string ipHash,
        CancellationToken cancellationToken = default
    ) =>
        await Set.FirstOrDefaultAsync(
            l => l.ArticleId == articleId && l.IpHash == ipHash,
            cancellationToken
        );

    public async Task<int> CountForArticleAsync(
        Guid articleId,
        CancellationToken cancellationToken = default
    ) => await Set.CountAsync(l => l.ArticleId == articleId, cancellationToken);
}
