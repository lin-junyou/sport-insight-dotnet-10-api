using SportInsight.Core.Enums;

namespace SportInsight.Core.DTOs.Comments;

public record CommentDto(
    Guid Id,
    string Content,
    CommentStatus Status,
    Guid ArticleId,
    Guid? UserId,
    string UserName,
    string? UserAvatarUrl,
    Guid? ParentCommentId,
    DateTime CreatedAt,
    IReadOnlyList<CommentDto> Replies
);

public record CreateCommentRequest(string Content, Guid? ParentCommentId);

public record GuestCommentRequest(
    string Content,
    Guid? ParentCommentId,
    string GuestName,
    string TurnstileToken
);

public record AdminCommentDto(
    Guid Id,
    string Content,
    CommentStatus Status,
    Guid ArticleId,
    string ArticleTitle,
    string UserName,
    DateTime CreatedAt
);
