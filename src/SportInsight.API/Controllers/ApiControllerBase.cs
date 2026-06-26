using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SportInsight.Core.Common;
using SportInsight.Core.Entities;

namespace SportInsight.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid? UserId
    {
        get
        {
            var sub =
                User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(sub, out var id) ? id : null;
        }
    }

    protected bool IsAdminOrEditor =>
        User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Editor);

    protected IActionResult HandleError(Result result)
    {
        var status = result.ErrorType switch
        {
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status400BadRequest,
        };
        return Problem(detail: result.Error, statusCode: status);
    }

    protected IActionResult FromResult<T>(Result<T> result) =>
        result.Succeeded ? Ok(result.Value) : HandleError(result);

    protected IActionResult FromResult(Result result) =>
        result.Succeeded ? NoContent() : HandleError(result);
}
