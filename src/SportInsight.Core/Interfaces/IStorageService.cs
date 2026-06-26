namespace SportInsight.Core.Interfaces;

/// <summary>The physical path on disk plus the relative storage key (no host/base prefix).</summary>
public record StoredFile(string StoredPath, string Key);

public interface IStorageService
{
    /// <summary>Persists a file and returns its physical path plus a relative storage key.</summary>
    Task<StoredFile> SaveAsync(
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default
    );

    Task DeleteAsync(string storedPath, CancellationToken cancellationToken = default);
}

/// <summary>
/// Translates between stored values (relative keys or external URLs) and absolute URLs.
/// Keys are stored without a base prefix so the public base can change per environment.
/// </summary>
public interface IMediaUrlResolver
{
    /// <summary>Key/relative path → absolute URL using the current base; external URLs pass through.</summary>
    string? Resolve(string? storedKeyOrUrl);

    /// <summary>Incoming URL → bare key (strips our base); external URLs are kept as-is.</summary>
    string? Normalize(string? incomingUrl);
}
