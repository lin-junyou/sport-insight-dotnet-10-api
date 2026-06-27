namespace SportInsight.Core.DTOs.Categories;

public record CategoryDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    int ArticleCount,
    string Language
);

public record CreateCategoryRequest(string Name, string? Description, string Language);

public record UpdateCategoryRequest(string Name, string? Description, string Language);
