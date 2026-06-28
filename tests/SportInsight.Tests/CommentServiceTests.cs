using Microsoft.AspNetCore.Identity;
using Moq;
using SportInsight.Core.Common;
using SportInsight.Core.DTOs.Comments;
using SportInsight.Core.Entities;
using SportInsight.Core.Enums;
using SportInsight.Core.Interfaces;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Service.Services;
using SportInsight.Service.Turnstile;
using Xunit;

namespace SportInsight.Tests;

public class CommentServiceTests
{
    private readonly Mock<ICommentRepository> _comments = new();
    private readonly Mock<IArticleRepository> _articles = new();
    private readonly Mock<UserManager<ApplicationUser>> _userManager;
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<ITurnstileService> _turnstile = new();
    private readonly CommentService _sut;

    public CommentServiceTests()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        _userManager = new Mock<UserManager<ApplicationUser>>(
            store.Object,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null
        );

        _sut = new CommentService(
            _comments.Object,
            _articles.Object,
            _userManager.Object,
            _uow.Object,
            _turnstile.Object
        );
    }

    [Fact]
    public async Task CreateGuestAsync_turnstile_pass_creates_pending_comment_with_guest_name()
    {
        var articleId = Guid.NewGuid();
        _articles
            .Setup(r => r.GetStatusAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArticleStatus.Published);
        _turnstile
            .Setup(t =>
                t.VerifyAsync(
                    It.IsAny<string>(),
                    It.IsAny<string?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(true);

        var request = new GuestCommentRequest("Hello world", null, "John Doe", "token123");
        var result = await _sut.CreateGuestAsync(articleId, request, "1.2.3.4");

        Assert.True(result.Succeeded);
        Assert.Equal(CommentStatus.Pending, result.Value!.Status);
        Assert.Null(result.Value.UserId);
        Assert.Equal("John Doe", result.Value.UserName);
        _comments.Verify(
            r =>
                r.AddAsync(
                    It.Is<Comment>(c =>
                        c.Status == CommentStatus.Pending
                        && c.UserId == null
                        && c.GuestName == "John Doe"
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateGuestAsync_turnstile_fail_returns_validation_and_no_comment_created()
    {
        var articleId = Guid.NewGuid();
        _articles
            .Setup(r => r.GetStatusAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArticleStatus.Published);
        _turnstile
            .Setup(t =>
                t.VerifyAsync(
                    It.IsAny<string>(),
                    It.IsAny<string?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(false);

        var request = new GuestCommentRequest("Hello world", null, "John Doe", "bad-token");
        var result = await _sut.CreateGuestAsync(articleId, request, "1.2.3.4");

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        _comments.Verify(
            r => r.AddAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateGuestAsync_empty_guest_name_returns_validation_before_turnstile()
    {
        var articleId = Guid.NewGuid();
        _articles
            .Setup(r => r.GetStatusAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArticleStatus.Published);

        var request = new GuestCommentRequest("Hello world", null, "   ", "token123");
        var result = await _sut.CreateGuestAsync(articleId, request, "1.2.3.4");

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        // Turnstile should never be called — validation short-circuits first
        _turnstile.Verify(
            t =>
                t.VerifyAsync(
                    It.IsAny<string>(),
                    It.IsAny<string?>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
        _comments.Verify(
            r => r.AddAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Fact]
    public async Task CreateGuestAsync_parent_not_found_returns_validation()
    {
        var articleId = Guid.NewGuid();
        var parentId = Guid.NewGuid();
        _articles
            .Setup(r => r.GetStatusAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArticleStatus.Published);
        _turnstile
            .Setup(t =>
                t.VerifyAsync(
                    It.IsAny<string>(),
                    It.IsAny<string?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(true);
        _comments
            .Setup(r => r.GetByIdAsync(parentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Comment?)null);

        var request = new GuestCommentRequest("Reply", parentId, "Jane", "token");
        var result = await _sut.CreateGuestAsync(articleId, request, "1.2.3.4");

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        _comments.Verify(
            r => r.AddAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Fact]
    public async Task CreateGuestAsync_parent_belongs_to_different_article_returns_validation()
    {
        var articleId = Guid.NewGuid();
        var parentId = Guid.NewGuid();
        var otherArticleId = Guid.NewGuid();
        _articles
            .Setup(r => r.GetStatusAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArticleStatus.Published);
        _turnstile
            .Setup(t =>
                t.VerifyAsync(
                    It.IsAny<string>(),
                    It.IsAny<string?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(true);
        _comments
            .Setup(r => r.GetByIdAsync(parentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new Comment
                {
                    Id = parentId,
                    ArticleId = otherArticleId,
                    Content = "other",
                }
            );

        var request = new GuestCommentRequest("Reply", parentId, "Jane", "token");
        var result = await _sut.CreateGuestAsync(articleId, request, "1.2.3.4");

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        _comments.Verify(
            r => r.AddAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Fact]
    public async Task CreateGuestAsync_valid_parent_same_article_creates_comment()
    {
        var articleId = Guid.NewGuid();
        var parentId = Guid.NewGuid();
        _articles
            .Setup(r => r.GetStatusAsync(articleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArticleStatus.Published);
        _turnstile
            .Setup(t =>
                t.VerifyAsync(
                    It.IsAny<string>(),
                    It.IsAny<string?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(true);
        _comments
            .Setup(r => r.GetByIdAsync(parentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new Comment
                {
                    Id = parentId,
                    ArticleId = articleId,
                    Content = "parent",
                }
            );

        var request = new GuestCommentRequest("Reply", parentId, "Jane", "token");
        var result = await _sut.CreateGuestAsync(articleId, request, "1.2.3.4");

        Assert.True(result.Succeeded);
        Assert.Equal(parentId, result.Value!.ParentCommentId);
        _comments.Verify(
            r =>
                r.AddAsync(
                    It.Is<Comment>(c => c.ParentCommentId == parentId),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }
}
