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
}
