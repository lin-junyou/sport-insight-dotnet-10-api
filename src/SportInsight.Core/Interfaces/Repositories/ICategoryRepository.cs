using SportInsight.Core.DTOs.Categories;
using SportInsight.Core.Entities;

namespace SportInsight.Core.Interfaces.Repositories;

public interface ICategoryRepository : IRepository<Category>
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Category?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<bool> SlugExistsAsync(
        string slug,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default
    );
    Task<bool> HasArticlesAsync(Guid categoryId, CancellationToken cancellationToken = default);
}
