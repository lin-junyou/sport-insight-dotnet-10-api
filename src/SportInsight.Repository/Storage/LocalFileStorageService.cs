using Microsoft.Extensions.Options;
using SportInsight.Core.Interfaces;

namespace SportInsight.Repository.Storage;

public class LocalFileStorageService : IStorageService
{
    private readonly StorageOptions _options;

    public LocalFileStorageService(IOptions<StorageOptions> options) => _options = options.Value;

    public async Task<StoredFile> SaveAsync(
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default
    )
    {
        var now = DateTime.UtcNow;
        var subFolder = Path.Combine(now.Year.ToString("D4"), now.Month.ToString("D2"));
        var extension = Path.GetExtension(fileName);
        var safeName = $"{Guid.NewGuid():n}{extension}";

        var targetDir = Path.Combine(GetRoot(), subFolder);
        Directory.CreateDirectory(targetDir);

        var physicalPath = Path.Combine(targetDir, safeName);
        await using (var fs = new FileStream(physicalPath, FileMode.Create, FileAccess.Write))
        {
            await content.CopyToAsync(fs, cancellationToken);
        }

        var key = $"{subFolder.Replace(Path.DirectorySeparatorChar, '/')}/{safeName}";
        return new StoredFile(physicalPath, key);
    }

    public Task DeleteAsync(string storedPath, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(storedPath) && File.Exists(storedPath))
            File.Delete(storedPath);

        return Task.CompletedTask;
    }

    private string GetRoot() =>
        Path.IsPathRooted(_options.RootPath)
            ? _options.RootPath
            : Path.Combine(Directory.GetCurrentDirectory(), _options.RootPath);
}
