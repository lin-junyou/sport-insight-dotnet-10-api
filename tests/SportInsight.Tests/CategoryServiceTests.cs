using Moq;
using SportInsight.Core.Common;
using SportInsight.Core.DTOs.Categories;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Service.Services;
using Xunit;

namespace SportInsight.Tests;

public class CategoryServiceTests
{
    private readonly Mock<ICategoryRepository> _repo = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly CategoryService _sut;

    public CategoryServiceTests()
    {
        _sut = new CategoryService(_repo.Object, _uow.Object);
    }

    [Fact]
    public async Task CreateAsync_creates_when_slug_is_free()
    {
        _repo
            .Setup(r =>
                r.SlugExistsAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    null,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(false);

        var result = await _sut.CreateAsync(
            new CreateCategoryRequest("Sports Nutrition", "desc", "en")
        );

        Assert.True(result.Succeeded);
        Assert.Equal("sports-nutrition", result.Value!.Slug);
        _repo.Verify(
            r => r.AddAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_returns_conflict_when_slug_exists()
    {
        _repo
            .Setup(r =>
                r.SlugExistsAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    null,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(true);

        var result = await _sut.CreateAsync(
            new CreateCategoryRequest("Sports Nutrition", null, "en")
        );

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_blocks_when_category_has_articles()
    {
        var id = Guid.NewGuid();
        _repo
            .Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new Category
                {
                    Id = id,
                    Name = "X",
                    Slug = "x",
                }
            );
        _repo.Setup(r => r.HasArticlesAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _sut.DeleteAsync(id);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        _repo.Verify(r => r.Remove(It.IsAny<Category>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_returns_notfound_for_missing_category()
    {
        _repo
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Category?)null);

        var result = await _sut.DeleteAsync(Guid.NewGuid());

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }
}
