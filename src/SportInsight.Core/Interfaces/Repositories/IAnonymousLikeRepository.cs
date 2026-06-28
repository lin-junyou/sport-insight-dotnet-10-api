using SportInsight.Core.Entities;

namespace SportInsight.Core.Interfaces.Repositories;

public interface IAnonymousLikeRepository : IRepository<AnonymousLike>
{
    Task<AnonymousLike?> GetAsync(
        Guid articleId,
        string ipHash,
        CancellationToken cancellationToken = default
    );

    Task<int> CountForArticleAsync(Guid articleId, CancellationToken cancellationToken = default);
}
