namespace SportInsight.Core.DTOs.Categories;

public record CategoryDto(Guid Id, string Name, string Slug, string? Description, int ArticleCount);

public record CreateCategoryRequest(string Name, string? Description);

public record UpdateCategoryRequest(string Name, string? Description);
