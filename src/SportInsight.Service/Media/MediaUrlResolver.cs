using Microsoft.Extensions.Options;
using SportInsight.Core.Interfaces;
using SportInsight.Repository.Storage;

namespace SportInsight.Service.Media;

/// <summary>
/// Resolves stored media values against the current <see cref="StorageOptions.PublicBaseUrl"/>.
/// Stored values are bare keys (e.g. "2026/06/abc.png") or external absolute URLs.
/// </summary>
public class MediaUrlResolver : IMediaUrlResolver
{
    private readonly string _base;

    public MediaUrlResolver(IOptions<StorageOptions> options) =>
        _base = options.Value.PublicBaseUrl.TrimEnd('/');

    public string? Resolve(string? storedKeyOrUrl)
    {
        if (string.IsNullOrWhiteSpace(storedKeyOrUrl))
            return null;
        if (IsAbsolute(storedKeyOrUrl))
            return storedKeyOrUrl;
        return $"{_base}/{storedKeyOrUrl.TrimStart('/')}";
    }

    public string? Normalize(string? incomingUrl)
    {
        if (string.IsNullOrWhiteSpace(incomingUrl))
            return null;

        var value = incomingUrl.Trim();

        // A value produced by our own base → strip it back to a bare key.
        if (value.StartsWith(_base + "/", StringComparison.OrdinalIgnoreCase))
            return value[_base.Length..].TrimStart('/');

        // External absolute URL → keep as-is.
        if (IsAbsolute(value))
            return value;

        // Already a relative/bare key.
        return value.TrimStart('/');
    }

    private static bool IsAbsolute(string value) =>
        value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
}
