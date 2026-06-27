using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportInsight.Core.DTOs.Settings;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces.Services;

namespace SportInsight.API.Controllers.Admin;

[Authorize(Roles = RoleNames.Admin)]
[Route("api/admin/settings")]
public class AdminSettingsController : ApiControllerBase
{
    private readonly ISettingsService _settings;

    public AdminSettingsController(ISettingsService settings) => _settings = settings;

    [HttpPut]
    public async Task<IActionResult> Update(
        [FromBody] UpdateSiteSettingsRequest req,
        CancellationToken ct
    ) => Ok(await _settings.UpdateAsync(req, ct));
}
