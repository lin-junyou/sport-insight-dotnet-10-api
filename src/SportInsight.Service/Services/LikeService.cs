using SportInsight.Core.Common;
using SportInsight.Core.Entities;
using SportInsight.Core.Enums;
using SportInsight.Core.Interfaces;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Core.Interfaces.Services;

namespace SportInsight.Service.Services;

public class LikeService : ILikeService
{
    private readonly IArticleLikeRepository _likes;
    private readonly IArticleRepository _articles;
    private readonly IUnitOfWork _unitOfWork;

    public LikeService(
        IArticleLikeRepository likes,
        IArticleRepository articles,
        IUnitOfWork unitOfWork
    )
    {
        _likes = likes;
        _articles = articles;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<LikeResult>> ToggleAsync(
        Guid articleId,
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        // Only published articles are interactive; drafts/archived are invisible to readers.
        if (await _articles.GetStatusAsync(articleId, cancellationToken) != ArticleStatus.Published)
            return Result<LikeResult>.NotFound("Article not found.");

        var existing = await _likes.GetAsync(articleId, userId, cancellationToken);
        bool liked;

        if (existing is null)
        {
            await _likes.AddAsync(
                new ArticleLike
                {
                    Id = Guid.NewGuid(),
                    ArticleId = articleId,
                    UserId = userId,
                },
                cancellationToken
            );
            liked = true;
        }
        else
        {
            _likes.Remove(existing);
            liked = false;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var count = await _likes.CountForArticleAsync(articleId, cancellationToken);
        return Result<LikeResult>.Success(new LikeResult(liked, count));
    }

    public async Task<Result<LikeResult>> AdjustAnonymousAsync(
        Guid articleId,
        bool liked,
        CancellationToken ct = default
    )
    {
        if (await _articles.GetStatusAsync(articleId, ct) != ArticleStatus.Published)
            return Result<LikeResult>.NotFound("Article not found.");

        var article = await _articles.GetByIdAsync(articleId, ct);
        if (article is null)
            return Result<LikeResult>.NotFound("Article not found.");

        article.AnonymousLikes = Math.Max(0, article.AnonymousLikes + (liked ? 1 : -1));
        await _unitOfWork.SaveChangesAsync(ct);

        var memberCount = await _likes.CountForArticleAsync(articleId, ct);
        return Result<LikeResult>.Success(
            new LikeResult(liked, memberCount + article.AnonymousLikes)
        );
    }
}
