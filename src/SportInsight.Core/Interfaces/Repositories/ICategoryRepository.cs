using SportInsight.Core.DTOs.Categories;
using SportInsight.Core.Entities;

namespace SportInsight.Core.Interfaces.Repositories;

public interface ICategoryRepository : IRepository<Category>
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(
        string? language = null,
        CancellationToken cancellationToken = default
    );
    Task<Category?> GetBySlugAsync(
        string slug,
        string language,
        CancellationToken cancellationToken = default
    );
    Task<bool> SlugExistsAsync(
        string slug,
        string language,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default
    );
    Task<bool> HasArticlesAsync(Guid categoryId, CancellationToken cancellationToken = default);
}
