using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using SportInsight.Core.DTOs.Articles;
using SportInsight.Core.Entities;
using SportInsight.Core.Enums;
using SportInsight.Core.Interfaces;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Service.Deploy;
using SportInsight.Service.Services;
using Xunit;

namespace SportInsight.Tests;

public class ArticleServiceTests
{
    private readonly Mock<IArticleRepository> _articles = new();
    private readonly Mock<ICategoryRepository> _categories = new();
    private readonly Mock<ITagRepository> _tags = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IMediaUrlResolver> _urls = new();
    private readonly ArticleService _sut;

    public ArticleServiceTests()
    {
        var debouncer = new DeployHookDebouncer(
            new Mock<IServiceScopeFactory>().Object,
            Options.Create(new DeployHookOptions()),
            NullLogger<DeployHookDebouncer>.Instance
        );
        _urls.Setup(u => u.Normalize(It.IsAny<string?>())).Returns((string? s) => s);
        _tags
            .Setup(t =>
                t.GetOrCreateByNamesAsync(
                    It.IsAny<IReadOnlyList<string>>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new List<Tag>());
        _sut = new ArticleService(
            _articles.Object,
            _categories.Object,
            _tags.Object,
            _uow.Object,
            _urls.Object,
            debouncer
        );
    }

    [Fact]
    public async Task CreateAsync_persists_IsFeatured_flag()
    {
        _categories
            .Setup(c => c.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _articles
            .Setup(a =>
                a.SlugExistsAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(false);
        _articles
            .Setup(a =>
                a.GetDetailBySlugAsync(
                    It.IsAny<string>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<bool>()
                )
            )
            .ReturnsAsync(StubDetail());

        Article? captured = null;
        _articles
            .Setup(a => a.AddAsync(It.IsAny<Article>(), It.IsAny<CancellationToken>()))
            .Callback<Article, CancellationToken>((a, _) => captured = a);

        var req = new CreateArticleRequest(
            "Title",
            "Summary",
            "Body",
            null,
            Guid.NewGuid(),
            new List<string>(),
            ArticleStatus.Draft,
            "en",
            null,
            IsFeatured: true
        );

        var result = await _sut.CreateAsync(req, Guid.NewGuid());

        Assert.True(result.Succeeded);
        Assert.NotNull(captured);
        Assert.True(captured!.IsFeatured);
    }

    [Fact]
    public async Task GetFeaturedAsync_clamps_take_and_passes_language()
    {
        _articles
            .Setup(a =>
                a.GetFeaturedAsync(
                    It.IsAny<string?>(),
                    It.IsAny<int>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new List<ArticleListItemDto>());

        await _sut.GetFeaturedAsync("en", 999);
        _articles.Verify(
            a => a.GetFeaturedAsync("en", 10, It.IsAny<CancellationToken>()),
            Times.Once
        );

        await _sut.GetFeaturedAsync("en", 0);
        _articles.Verify(
            a => a.GetFeaturedAsync("en", 5, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    private static ArticleDetailDto StubDetail() =>
        new(
            Guid.NewGuid(),
            "Title",
            "title",
            "Summary",
            "Body",
            null,
            ArticleStatus.Draft,
            Guid.NewGuid(),
            "Cat",
            "cat",
            Guid.NewGuid(),
            "Author",
            null,
            0,
            0,
            0,
            false,
            new List<TagDto>(),
            null,
            DateTime.UtcNow,
            DateTime.UtcNow,
            "en",
            null,
            new List<ArticleTranslationDto>(),
            false
        );
}
