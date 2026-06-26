using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces.Services;

namespace SportInsight.API.Controllers.Admin;

[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Editor}")]
[Route("api/admin/dashboard")]
public class DashboardController : ApiControllerBase
{
    private readonly IDashboardService _dashboard;

    public DashboardController(IDashboardService dashboard) => _dashboard = dashboard;

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(CancellationToken ct) =>
        Ok(await _dashboard.GetStatsAsync(ct));
}
