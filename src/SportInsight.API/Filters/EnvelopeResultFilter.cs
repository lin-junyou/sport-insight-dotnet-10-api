using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SportInsight.API.Contracts;
using SportInsight.API.Http;

namespace SportInsight.API.Filters;

/// <summary>
/// Wraps successful controller results in the standard <see cref="ApiResponse"/> envelope.
/// Error results produced by the app (<c>HandleError</c>, the model-state factory, the
/// exception middleware, auth challenges) are already enveloped, so they are left untouched.
/// </summary>
public class EnvelopeResultFilter : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        var requestId = context.HttpContext.GetRequestId();

        switch (context.Result)
        {
            // Already enveloped (errors) or framework problem payloads → leave as-is.
            case ObjectResult { Value: ApiResponse }:
            case ObjectResult { Value: ProblemDetails }:
                return;

            // Any value-carrying result (Ok(dto), Created(dto), 200/400/…) → wrap the value,
            // preserving the status code.
            case ObjectResult objectResult:
                objectResult.Value = ApiResponse.Ok(objectResult.Value, requestId);
                objectResult.DeclaredType = typeof(ApiResponse);
                return;

            // Bodyless success (NoContent/Ok()/empty) → emit a 200 envelope with null data.
            case OkResult:
            case NoContentResult:
            case EmptyResult:
                context.Result = new ObjectResult(ApiResponse.Ok(null, requestId))
                {
                    StatusCode = StatusCodes.Status200OK,
                };
                return;
        }
    }

    public void OnResultExecuted(ResultExecutedContext context) { }
}
