namespace SportInsight.API.Http;

/// <summary>
/// Assigns a request id to every request (from an inbound <c>X-Request-Id</c> header
/// or the framework trace id), stashes it on <see cref="HttpContext.Items"/>, and echoes
/// it back as a response header. The envelope reads it for <c>meta.request_id</c>.
/// </summary>
public class RequestIdMiddleware
{
    public const string HeaderName = "X-Request-Id";
    public const string ItemKey = "RequestId";

    private readonly RequestDelegate _next;

    public RequestIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = context.Request.Headers[HeaderName].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(requestId))
            requestId = context.TraceIdentifier;

        context.Items[ItemKey] = requestId;
        context.Response.Headers[HeaderName] = requestId;

        await _next(context);
    }
}

public static class RequestIdHttpContextExtensions
{
    public static string GetRequestId(this HttpContext context) =>
        context.Items.TryGetValue(RequestIdMiddleware.ItemKey, out var value)
        && value is string requestId
            ? requestId
            : context.TraceIdentifier;
}
