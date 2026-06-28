using System.Net;

namespace SportInsight.API.Middleware;

/// <summary>
/// Optionally resolves the real client IP from <c>CF-Connecting-IP</c> when the app is
/// deployed behind Cloudflare.
///
/// <b>Security requirement:</b> set <c>Cloudflare:TrustConnectingIp = true</c> (env:
/// <c>CLOUDFLARE__TRUSTCONNECTINGIP=true</c>) ONLY after firewalling the origin server to
/// accept inbound traffic exclusively from Cloudflare's published IP ranges. Without that
/// firewall rule any client can inject the header and bypass rate-limiting / anonymous-like
/// dedup. The default is <c>false</c> (safe for direct-connect and development).
///
/// The <c>X-Forwarded-For</c> fallback has been intentionally removed; it is trivially
/// spoofable and provides no meaningful security benefit.
/// </summary>
public class RealClientIpMiddleware(RequestDelegate next, IConfiguration configuration)
{
    private readonly bool _trustConnectingIp = configuration.GetValue<bool>(
        "Cloudflare:TrustConnectingIp"
    );

    public async Task InvokeAsync(HttpContext context)
    {
        if (_trustConnectingIp)
        {
            var cfIp = context.Request.Headers["CF-Connecting-IP"].FirstOrDefault();
            if (IPAddress.TryParse(cfIp, out var ip))
            {
                context.Connection.RemoteIpAddress = ip;
            }
        }
        // When TrustConnectingIp is false (default/dev) the raw socket IP is used as-is.

        await next(context);
    }
}
