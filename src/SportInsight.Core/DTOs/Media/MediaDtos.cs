namespace SportInsight.Core.DTOs.Media;

public record MediaFileDto(
    Guid Id,
    string FileName,
    string Url,
    string ContentType,
    long Size,
    DateTime CreatedAt
);
