using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces.Services;

namespace SportInsight.API.Controllers.Admin;

[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Editor}")]
[Route("api/admin/media")]
public class MediaController : ApiControllerBase
{
    private readonly IMediaService _media;

    public MediaController(IMediaService media) => _media = media;

    [HttpGet]
    public async Task<IActionResult> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 24,
        CancellationToken ct = default
    ) => Ok(await _media.GetPagedAsync(page, pageSize, ct));

    [HttpPost]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest("No file provided.");
        if (UserId is not { } uploaderId)
            return Unauthorized();

        await using var stream = file.OpenReadStream();
        var upload = new UploadFile(stream, file.FileName, file.ContentType, file.Length);
        var result = await _media.UploadAsync(upload, uploaderId, ct);
        return result.Succeeded ? Ok(result.Value) : HandleError(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        FromResult(await _media.DeleteAsync(id, ct));
}
