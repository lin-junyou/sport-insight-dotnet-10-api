namespace SportInsight.Core.DTOs.Tags;

public record TagListItemDto(Guid Id, string Name, string Slug, int ArticleCount);

public record CreateTagRequest(string Name);

public record UpdateTagRequest(string Name);
