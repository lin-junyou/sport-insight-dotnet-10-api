using Microsoft.AspNetCore.Identity;
using SportInsight.Core.Common;
using SportInsight.Core.DTOs.Comments;
using SportInsight.Core.DTOs.Common;
using SportInsight.Core.Entities;
using SportInsight.Core.Enums;
using SportInsight.Core.Interfaces;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Core.Interfaces.Services;
using SportInsight.Service.Turnstile;

namespace SportInsight.Service.Services;

public class CommentService : ICommentService
{
    private readonly ICommentRepository _comments;
    private readonly IArticleRepository _articles;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITurnstileService _turnstile;

    public CommentService(
        ICommentRepository comments,
        IArticleRepository articles,
        UserManager<ApplicationUser> userManager,
        IUnitOfWork unitOfWork,
        ITurnstileService turnstile
    )
    {
        _comments = comments;
        _articles = articles;
        _userManager = userManager;
        _unitOfWork = unitOfWork;
        _turnstile = turnstile;
    }

    public async Task<IReadOnlyList<CommentDto>> GetForArticleAsync(
        Guid articleId,
        CancellationToken cancellationToken = default
    )
    {
        // Don't expose comments for unpublished articles.
        if (await _articles.GetStatusAsync(articleId, cancellationToken) != ArticleStatus.Published)
            return Array.Empty<CommentDto>();
        return await _comments.GetForArticleAsync(articleId, cancellationToken);
    }

    public async Task<Result<CommentDto>> CreateAsync(
        Guid articleId,
        CreateCommentRequest request,
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        // Only published articles accept comments.
        if (await _articles.GetStatusAsync(articleId, cancellationToken) != ArticleStatus.Published)
            return Result<CommentDto>.NotFound("Article not found.");

        if (string.IsNullOrWhiteSpace(request.Content))
            return Result<CommentDto>.Validation("Comment cannot be empty.");

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return Result<CommentDto>.Failure(ErrorType.Unauthorized, "User not found.");

        if (request.ParentCommentId.HasValue)
        {
            var parent = await _comments.GetByIdAsync(
                request.ParentCommentId.Value,
                cancellationToken
            );
            if (parent is null || parent.ArticleId != articleId)
                return Result<CommentDto>.Validation("找不到要回覆的留言。");
        }

        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            Content = request.Content.Trim(),
            Status = CommentStatus.Approved,
            ArticleId = articleId,
            UserId = userId,
            ParentCommentId = request.ParentCommentId,
        };

        await _comments.AddAsync(comment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new CommentDto(
            comment.Id,
            comment.Content,
            comment.Status,
            articleId,
            userId,
            user.DisplayName,
            user.AvatarUrl,
            comment.ParentCommentId,
            comment.CreatedAt,
            Array.Empty<CommentDto>()
        );

        return Result<CommentDto>.Success(dto);
    }

    public Task<PagedResult<AdminCommentDto>> GetForModerationAsync(
        int page,
        int pageSize,
        CommentStatus? status,
        CancellationToken cancellationToken = default
    ) =>
        _comments.GetPagedForModerationAsync(
            Math.Max(1, page),
            Math.Clamp(pageSize, 1, 50),
            status,
            cancellationToken
        );

    public async Task<Result> SetStatusAsync(
        Guid id,
        CommentStatus status,
        CancellationToken cancellationToken = default
    )
    {
        var comment = await _comments.GetByIdAsync(id, cancellationToken);
        if (comment is null)
            return Result.NotFound("Comment not found.");

        comment.Status = status;
        _comments.Update(comment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var comment = await _comments.GetByIdAsync(id, cancellationToken);
        if (comment is null)
            return Result.NotFound("Comment not found.");

        _comments.Remove(comment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<CommentDto>> CreateGuestAsync(
        Guid articleId,
        GuestCommentRequest request,
        string? remoteIp,
        CancellationToken cancellationToken = default
    )
    {
        if (await _articles.GetStatusAsync(articleId, cancellationToken) != ArticleStatus.Published)
            return Result<CommentDto>.NotFound("Article not found.");

        if (string.IsNullOrWhiteSpace(request.GuestName))
            return Result<CommentDto>.Validation("名稱為必填");

        if (string.IsNullOrWhiteSpace(request.Content))
            return Result<CommentDto>.Validation("Comment cannot be empty.");

        if (!await _turnstile.VerifyAsync(request.TurnstileToken, remoteIp, cancellationToken))
            return Result<CommentDto>.Validation("人機驗證失敗，請重試。");

        if (request.ParentCommentId.HasValue)
        {
            var parent = await _comments.GetByIdAsync(
                request.ParentCommentId.Value,
                cancellationToken
            );
            if (parent is null || parent.ArticleId != articleId)
                return Result<CommentDto>.Validation("找不到要回覆的留言。");
        }

        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            Content = request.Content.Trim(),
            Status = CommentStatus.Pending,
            ArticleId = articleId,
            UserId = null,
            GuestName = request.GuestName.Trim(),
            ParentCommentId = request.ParentCommentId,
        };

        await _comments.AddAsync(comment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new CommentDto(
            comment.Id,
            comment.Content,
            comment.Status,
            articleId,
            null,
            comment.GuestName,
            null,
            comment.ParentCommentId,
            comment.CreatedAt,
            Array.Empty<CommentDto>()
        );

        return Result<CommentDto>.Success(dto);
    }
}
