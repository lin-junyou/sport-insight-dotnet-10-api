using Microsoft.EntityFrameworkCore;
using Moq;
using SportInsight.Core.Common;
using SportInsight.Core.Entities;
using SportInsight.Core.Enums;
using SportInsight.Core.Interfaces;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Service.Services;
using Xunit;

namespace SportInsight.Tests;

public class LikeServiceTests
{
    private readonly Mock<IArticleLikeRepository> _likes = new();
    private readonly Mock<IArticleRepository> _articles = new();
    private readonly Mock<IAnonymousLikeRepository> _anonymousLikes = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly LikeService _sut;

    public LikeServiceTests()
    {
        _sut = new LikeService(
            _likes.Object,
            _articles.Object,
            _anonymousLikes.Object,
            _uow.Object
        );
    }

    [Fact]
    public async Task ToggleAsync_returns_notfound_for_missing_article()
    {
        _articles
            .Setup(r => r.GetStatusAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ArticleStatus?)null);

        var result = await _sut.ToggleAsync(Guid.NewGuid(), Guid.NewGuid());

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task ToggleAsync_returns_notfound_for_unpublished_article()
    {
        _articles
            .Setup(r => r.GetStatusAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArticleStatus.Draft);

        var result = await _sut.ToggleAsync(Guid.NewGuid(), Guid.NewGuid());

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        _likes.Verify(
            r => r.AddAsync(It.IsAny<ArticleLike>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Fact]
    public async Task ToggleAsync_adds_like_when_not_liked_yet()
    {
        var articleId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _articles
            .Setup(r => r.GetStatusAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArticleStatus.Published);
        _likes
            .Setup(r => r.GetAsync(articleId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ArticleLike?)null);
        _likes
            .Setup(r => r.CountForArticleAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var result = await _sut.ToggleAsync(articleId, userId);

        Assert.True(result.Succeeded);
        Assert.True(result.Value!.Liked);
        Assert.Equal(1, result.Value.LikeCount);
        _likes.Verify(
            r => r.AddAsync(It.IsAny<ArticleLike>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
        _likes.Verify(r => r.Remove(It.IsAny<ArticleLike>()), Times.Never);
    }

    [Fact]
    public async Task ToggleAsync_removes_like_when_already_liked()
    {
        var articleId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var existing = new ArticleLike
        {
            Id = Guid.NewGuid(),
            ArticleId = articleId,
            UserId = userId,
        };
        _articles
            .Setup(r => r.GetStatusAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArticleStatus.Published);
        _likes
            .Setup(r => r.GetAsync(articleId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _likes
            .Setup(r => r.CountForArticleAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        var result = await _sut.ToggleAsync(articleId, userId);

        Assert.True(result.Succeeded);
        Assert.False(result.Value!.Liked);
        Assert.Equal(0, result.Value.LikeCount);
        _likes.Verify(r => r.Remove(existing), Times.Once);
        _likes.Verify(
            r => r.AddAsync(It.IsAny<ArticleLike>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    // ── AdjustAnonymousAsync ─────────────────────────────────────────────────

    [Fact]
    public async Task AdjustAnonymousAsync_returns_notfound_for_unpublished_article()
    {
        _articles
            .Setup(r => r.GetStatusAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArticleStatus.Draft);

        var result = await _sut.AdjustAnonymousAsync(Guid.NewGuid(), true, "1.2.3.4");

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        _anonymousLikes.Verify(
            r => r.AddAsync(It.IsAny<AnonymousLike>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Fact]
    public async Task AdjustAnonymousAsync_liked_true_when_not_yet_liked_inserts_and_increments()
    {
        var articleId = Guid.NewGuid();
        var article = new Article { Id = articleId, AnonymousLikes = 0 };

        _articles
            .Setup(r => r.GetStatusAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArticleStatus.Published);
        _articles
            .Setup(r => r.GetByIdAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(article);
        _anonymousLikes
            .Setup(r => r.GetAsync(articleId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnonymousLike?)null);
        _likes
            .Setup(r => r.CountForArticleAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        var result = await _sut.AdjustAnonymousAsync(articleId, true, "1.2.3.4");

        Assert.True(result.Succeeded);
        Assert.True(result.Value!.Liked);
        Assert.Equal(3, result.Value.LikeCount); // 2 member + 1 anonymous
        _anonymousLikes.Verify(
            r => r.AddAsync(It.IsAny<AnonymousLike>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Fact]
    public async Task AdjustAnonymousAsync_liked_true_when_already_liked_by_same_ip_is_noop()
    {
        var articleId = Guid.NewGuid();
        var existingLike = new AnonymousLike
        {
            Id = Guid.NewGuid(),
            ArticleId = articleId,
            IpHash = "somehash",
        };
        var article = new Article { Id = articleId, AnonymousLikes = 1 };

        _articles
            .Setup(r => r.GetStatusAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArticleStatus.Published);
        _articles
            .Setup(r => r.GetByIdAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(article);
        _anonymousLikes
            .Setup(r => r.GetAsync(articleId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingLike);
        _likes
            .Setup(r => r.CountForArticleAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        var result = await _sut.AdjustAnonymousAsync(articleId, true, "1.2.3.4");

        Assert.True(result.Succeeded);
        Assert.True(result.Value!.Liked);
        Assert.Equal(1, result.Value.LikeCount); // 0 member + 1 anonymous (unchanged)
        _anonymousLikes.Verify(
            r => r.AddAsync(It.IsAny<AnonymousLike>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Fact]
    public async Task AdjustAnonymousAsync_liked_false_removes_row_and_decrements()
    {
        var articleId = Guid.NewGuid();
        var existingLike = new AnonymousLike
        {
            Id = Guid.NewGuid(),
            ArticleId = articleId,
            IpHash = "somehash",
        };
        var article = new Article { Id = articleId, AnonymousLikes = 3 };

        _articles
            .Setup(r => r.GetStatusAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArticleStatus.Published);
        _articles
            .Setup(r => r.GetByIdAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(article);
        _anonymousLikes
            .Setup(r => r.GetAsync(articleId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingLike);
        _likes
            .Setup(r => r.CountForArticleAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        var result = await _sut.AdjustAnonymousAsync(articleId, false, "1.2.3.4");

        Assert.True(result.Succeeded);
        Assert.False(result.Value!.Liked);
        Assert.Equal(4, result.Value.LikeCount); // 2 member + 2 anonymous (3-1=2)
        _anonymousLikes.Verify(r => r.Remove(existingLike), Times.Once);
        _anonymousLikes.Verify(
            r => r.AddAsync(It.IsAny<AnonymousLike>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Fact]
    public async Task AdjustAnonymousAsync_liked_false_when_not_liked_is_noop()
    {
        var articleId = Guid.NewGuid();
        var article = new Article { Id = articleId, AnonymousLikes = 2 };

        _articles
            .Setup(r => r.GetStatusAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArticleStatus.Published);
        _articles
            .Setup(r => r.GetByIdAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(article);
        _anonymousLikes
            .Setup(r => r.GetAsync(articleId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnonymousLike?)null);
        _likes
            .Setup(r => r.CountForArticleAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var result = await _sut.AdjustAnonymousAsync(articleId, false, "1.2.3.4");

        Assert.True(result.Succeeded);
        Assert.Equal(3, result.Value!.LikeCount); // 1 member + 2 anonymous (unchanged)
        _anonymousLikes.Verify(r => r.Remove(It.IsAny<AnonymousLike>()), Times.Never);
    }

    [Fact]
    public async Task AdjustAnonymousAsync_different_ips_each_add_one_row()
    {
        var articleId = Guid.NewGuid();
        var article = new Article { Id = articleId, AnonymousLikes = 0 };

        _articles
            .Setup(r => r.GetStatusAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArticleStatus.Published);
        _articles
            .Setup(r => r.GetByIdAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(article);
        _anonymousLikes
            .Setup(r => r.GetAsync(articleId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnonymousLike?)null); // neither IP has liked
        _likes
            .Setup(r => r.CountForArticleAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        await _sut.AdjustAnonymousAsync(articleId, true, "1.1.1.1");
        await _sut.AdjustAnonymousAsync(articleId, true, "2.2.2.2");

        _anonymousLikes.Verify(
            r => r.AddAsync(It.IsAny<AnonymousLike>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2)
        );
    }

    [Fact]
    public async Task AdjustAnonymousAsync_concurrent_insert_collision_returns_success_not_exception()
    {
        var articleId = Guid.NewGuid();
        var article = new Article { Id = articleId, AnonymousLikes = 5 };

        _articles
            .Setup(r => r.GetStatusAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArticleStatus.Published);
        _articles
            .Setup(r => r.GetByIdAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(article);
        _anonymousLikes
            .Setup(r => r.GetAsync(articleId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnonymousLike?)null); // appears unliked at check time
        _likes
            .Setup(r => r.CountForArticleAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(3);
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateException("duplicate key", (Exception?)null));

        var result = await _sut.AdjustAnonymousAsync(articleId, true, "1.2.3.4");

        // Must succeed (no 500) and treat as already liked
        Assert.True(result.Succeeded);
        Assert.True(result.Value!.Liked);
        // article.AnonymousLikes was incremented to 6 then reverted to 5; member count = 3
        Assert.Equal(8, result.Value.LikeCount);
    }
}
