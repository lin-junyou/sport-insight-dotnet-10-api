using System.Net;

namespace SportInsight.API.Middleware;

/// <summary>
/// Resolves the real client IP when the app sits behind Cloudflare (or any reverse proxy).
/// Cloudflare always injects CF-Connecting-IP with the original visitor IP; X-Forwarded-For
/// is used as a fallback for other proxies. The resolved address is written back to
/// <see cref="ConnectionInfo.RemoteIpAddress"/> so that both the rate limiter and the
/// anonymous-like dedup logic see the actual client IP rather than the CDN edge IP.
/// </summary>
public class RealClientIpMiddleware
{
    private readonly RequestDelegate _next;

    public RealClientIpMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var cfIp = context.Request.Headers["CF-Connecting-IP"].FirstOrDefault();
        if (IPAddress.TryParse(cfIp, out var ip))
        {
            context.Connection.RemoteIpAddress = ip;
        }
        else
        {
            var xff = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            var first = xff?.Split(',')[0].Trim();
            if (IPAddress.TryParse(first, out ip))
            {
                context.Connection.RemoteIpAddress = ip;
            }
        }

        await _next(context);
    }
}
