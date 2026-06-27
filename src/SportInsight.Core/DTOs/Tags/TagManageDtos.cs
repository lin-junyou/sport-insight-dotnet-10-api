namespace SportInsight.Core.DTOs.Tags;

public record TagListItemDto(Guid Id, string Name, string Slug, int ArticleCount, string Language);

public record CreateTagRequest(string Name, string Language);

public record UpdateTagRequest(string Name, string Language);
