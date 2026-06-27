using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportInsight.Core.DTOs.Tags;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces.Services;

namespace SportInsight.API.Controllers.Admin;

[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Editor}")]
[Route("api/admin/tags")]
public class AdminTagsController : ApiControllerBase
{
    private readonly ITagService _tags;

    public AdminTagsController(ITagService tags) => _tags = tags;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        Ok(await _tags.GetAllAsync(cancellationToken: ct));

    [HttpPost]
    public async Task<IActionResult> Create(CreateTagRequest request, CancellationToken ct) =>
        FromResult(await _tags.CreateAsync(request, ct));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateTagRequest request,
        CancellationToken ct
    ) => FromResult(await _tags.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        FromResult(await _tags.DeleteAsync(id, ct));
}
