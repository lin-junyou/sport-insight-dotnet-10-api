using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportInsight.Core.Entities;
using SportInsight.Core.Enums;
using SportInsight.Core.Interfaces.Services;

namespace SportInsight.API.Controllers.Admin;

[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Editor}")]
[Route("api/admin/comments")]
public class AdminCommentsController : ApiControllerBase
{
    private readonly ICommentService _comments;

    public AdminCommentsController(ICommentService comments) => _comments = comments;

    [HttpGet]
    public async Task<IActionResult> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] CommentStatus? status = null,
        CancellationToken ct = default
    ) => Ok(await _comments.GetForModerationAsync(page, pageSize, status, ct));

    [HttpPut("{id:guid}/status")]
    public async Task<IActionResult> SetStatus(
        Guid id,
        [FromBody] CommentStatus status,
        CancellationToken ct
    ) => FromResult(await _comments.SetStatusAsync(id, status, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        FromResult(await _comments.DeleteAsync(id, ct));
}
