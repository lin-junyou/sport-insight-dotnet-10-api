using SportInsight.Core.Common;
using SportInsight.Core.DTOs.Categories;

namespace SportInsight.Core.Interfaces.Services;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(
        string? language = null,
        CancellationToken cancellationToken = default
    );
    Task<Result<CategoryDto>> CreateAsync(
        CreateCategoryRequest request,
        CancellationToken cancellationToken = default
    );
    Task<Result<CategoryDto>> UpdateAsync(
        Guid id,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken = default
    );
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
