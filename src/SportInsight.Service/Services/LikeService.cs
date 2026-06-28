using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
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
    private readonly IAnonymousLikeRepository _anonymousLikes;
    private readonly IUnitOfWork _unitOfWork;
    private readonly string _pepper;

    public LikeService(
        IArticleLikeRepository likes,
        IArticleRepository articles,
        IAnonymousLikeRepository anonymousLikes,
        IUnitOfWork unitOfWork,
        IOptions<AnonymousLikeOptions> options
    )
    {
        _likes = likes;
        _articles = articles;
        _anonymousLikes = anonymousLikes;
        _unitOfWork = unitOfWork;
        _pepper = options.Value.Pepper;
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
        string clientIp,
        CancellationToken ct = default
    )
    {
        if (await _articles.GetStatusAsync(articleId, ct) != ArticleStatus.Published)
            return Result<LikeResult>.NotFound("Article not found.");

        var ipHash = HashIp(clientIp);
        var existing = await _anonymousLikes.GetAsync(articleId, ipHash, ct);

        bool attemptedInsert = false;

        if (liked)
        {
            if (existing is null)
            {
                await _anonymousLikes.AddAsync(
                    new AnonymousLike
                    {
                        Id = Guid.NewGuid(),
                        ArticleId = articleId,
                        IpHash = ipHash,
                    },
                    ct
                );
                attemptedInsert = true;
            }
            // else: already liked by this IP — no-op
        }
        else
        {
            if (existing is not null)
            {
                _anonymousLikes.Remove(existing);
            }
            // else: not liked by this IP — no-op
        }

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (DbUpdateException) when (attemptedInsert)
        {
            // Concurrent same-IP insert collided with the unique index — treat as already liked.
            // Count rows directly so the returned total is accurate without stale in-memory state.
            var currentAnonCount = await _anonymousLikes.CountForArticleAsync(articleId, ct);
            var currentMemberCount = await _likes.CountForArticleAsync(articleId, ct);
            return Result<LikeResult>.Success(
                new LikeResult(true, currentMemberCount + currentAnonCount)
            );
        }

        // Use a row count instead of a denormalized counter so concurrent likes from
        // different IPs are never lost: each IP's row is independently protected by the
        // unique index, and the count is always derived from the actual persisted rows.
        var anonCount = await _anonymousLikes.CountForArticleAsync(articleId, ct);
        var memberCount = await _likes.CountForArticleAsync(articleId, ct);
        return Result<LikeResult>.Success(new LikeResult(liked, memberCount + anonCount));
    }

    private string HashIp(string ip)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(ip + _pepper));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
