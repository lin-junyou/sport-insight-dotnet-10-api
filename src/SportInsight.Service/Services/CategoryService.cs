using SportInsight.Core.Common;
using SportInsight.Core.DTOs.Categories;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Core.Interfaces.Services;

namespace SportInsight.Service.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categories;
    private readonly IUnitOfWork _unitOfWork;

    public CategoryService(ICategoryRepository categories, IUnitOfWork unitOfWork)
    {
        _categories = categories;
        _unitOfWork = unitOfWork;
    }

    public Task<IReadOnlyList<CategoryDto>> GetAllAsync(
        string? language = null,
        CancellationToken cancellationToken = default
    ) => _categories.GetAllAsync(language, cancellationToken);

    public async Task<Result<CategoryDto>> CreateAsync(
        CreateCategoryRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var slug = Slug.Generate(request.Name);
        if (await _categories.SlugExistsAsync(slug, request.Language, null, cancellationToken))
            return Result<CategoryDto>.Conflict("A category with a similar name already exists.");

        var category = new Category
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Slug = slug,
            Description = request.Description,
            Language = request.Language,
        };

        await _categories.AddAsync(category, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<CategoryDto>.Success(
            new CategoryDto(
                category.Id,
                category.Name,
                category.Slug,
                category.Description,
                0,
                category.Language
            )
        );
    }

    public async Task<Result<CategoryDto>> UpdateAsync(
        Guid id,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var category = await _categories.GetByIdAsync(id, cancellationToken);
        if (category is null)
            return Result<CategoryDto>.NotFound("Category not found.");

        var slug = Slug.Generate(request.Name);
        if (await _categories.SlugExistsAsync(slug, request.Language, id, cancellationToken))
            return Result<CategoryDto>.Conflict("A category with a similar name already exists.");

        category.Name = request.Name.Trim();
        category.Slug = slug;
        category.Description = request.Description;
        category.Language = request.Language;

        _categories.Update(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<CategoryDto>.Success(
            new CategoryDto(
                category.Id,
                category.Name,
                category.Slug,
                category.Description,
                0,
                category.Language
            )
        );
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _categories.GetByIdAsync(id, cancellationToken);
        if (category is null)
            return Result.NotFound("Category not found.");

        if (await _categories.HasArticlesAsync(id, cancellationToken))
            return Result.Conflict("Cannot delete a category that still has articles.");

        _categories.Remove(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
