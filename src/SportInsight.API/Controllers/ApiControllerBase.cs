using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SportInsight.API.Contracts;
using SportInsight.API.Http;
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
        var (status, code) = result.ErrorType switch
        {
            ErrorType.NotFound => (StatusCodes.Status404NotFound, ApiErrorCodes.NotFound),
            ErrorType.Validation => (StatusCodes.Status400BadRequest, ApiErrorCodes.Validation),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, ApiErrorCodes.Conflict),
            ErrorType.Unauthorized => (
                StatusCodes.Status401Unauthorized,
                ApiErrorCodes.Unauthorized
            ),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden, ApiErrorCodes.Forbidden),
            _ => (StatusCodes.Status400BadRequest, ApiErrorCodes.Validation),
        };

        var envelope = ApiResponse.Fail(
            code,
            result.Error ?? "Request failed.",
            details: null,
            HttpContext.GetRequestId()
        );
        return new ObjectResult(envelope) { StatusCode = status };
    }

    protected IActionResult FromResult<T>(Result<T> result) =>
        result.Succeeded ? Ok(result.Value) : HandleError(result);

    protected IActionResult FromResult(Result result) =>
        result.Succeeded ? NoContent() : HandleError(result);
}
