namespace SportInsight.Repository.Storage;

public class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>Absolute or content-root-relative directory where files are written.</summary>
    public string RootPath { get; set; } = "wwwroot/uploads";

    /// <summary>Public URL prefix that maps to <see cref="RootPath"/>.</summary>
    public string PublicBaseUrl { get; set; } = "/uploads";

    public long MaxFileSizeBytes { get; set; } = 5 * 1024 * 1024;

    // Raster formats only. SVG is intentionally excluded: it can embed scripts and
    // would execute in our origin if opened directly (stored XSS).
    public string[] AllowedContentTypes { get; set; } =
        { "image/jpeg", "image/png", "image/gif", "image/webp" };
}
