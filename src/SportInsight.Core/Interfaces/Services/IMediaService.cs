using SportInsight.Core.Common;
using SportInsight.Core.DTOs.Common;
using SportInsight.Core.DTOs.Media;

namespace SportInsight.Core.Interfaces.Services;

public record UploadFile(Stream Content, string FileName, string ContentType, long Length);

public interface IMediaService
{
    Task<PagedResult<MediaFileDto>> GetPagedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default
    );
    Task<Result<MediaFileDto>> UploadAsync(
        UploadFile file,
        Guid uploaderId,
        CancellationToken cancellationToken = default
    );
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
