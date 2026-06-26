using Microsoft.Extensions.Options;
using SportInsight.Core.Common;
using SportInsight.Core.DTOs.Common;
using SportInsight.Core.DTOs.Media;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Core.Interfaces.Services;
using SportInsight.Repository.Storage;

namespace SportInsight.Service.Services;

public class MediaService : IMediaService
{
    private readonly IMediaRepository _media;
    private readonly IStorageService _storage;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMediaUrlResolver _urls;
    private readonly StorageOptions _options;

    public MediaService(
        IMediaRepository media,
        IStorageService storage,
        IUnitOfWork unitOfWork,
        IMediaUrlResolver urls,
        IOptions<StorageOptions> options
    )
    {
        _media = media;
        _storage = storage;
        _unitOfWork = unitOfWork;
        _urls = urls;
        _options = options.Value;
    }

    public async Task<PagedResult<MediaFileDto>> GetPagedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default
    )
    {
        var paged = await _media.GetPagedAsync(
            Math.Max(1, page),
            Math.Clamp(pageSize, 1, 50),
            cancellationToken
        );
        var items = paged.Items.Select(m => m with { Url = _urls.Resolve(m.Url)! }).ToList();
        return new PagedResult<MediaFileDto>(items, paged.Page, paged.PageSize, paged.TotalCount);
    }

    public async Task<Result<MediaFileDto>> UploadAsync(
        UploadFile file,
        Guid uploaderId,
        CancellationToken cancellationToken = default
    )
    {
        if (file.Length <= 0)
            return Result<MediaFileDto>.Validation("File is empty.");

        if (file.Length > _options.MaxFileSizeBytes)
            return Result<MediaFileDto>.Validation(
                $"File exceeds the {_options.MaxFileSizeBytes / (1024 * 1024)}MB limit."
            );

        if (
            !_options.AllowedContentTypes.Contains(
                file.ContentType,
                StringComparer.OrdinalIgnoreCase
            )
        )
            return Result<MediaFileDto>.Validation("Unsupported file type.");

        var stored = await _storage.SaveAsync(
            file.Content,
            file.FileName,
            file.ContentType,
            cancellationToken
        );

        var media = new MediaFile
        {
            Id = Guid.NewGuid(),
            FileName = file.FileName,
            StoredPath = stored.StoredPath,
            StorageKey = stored.Key,
            ContentType = file.ContentType,
            Size = file.Length,
            UploadedById = uploaderId,
        };

        await _media.AddAsync(media, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MediaFileDto>.Success(
            new MediaFileDto(
                media.Id,
                media.FileName,
                _urls.Resolve(media.StorageKey)!,
                media.ContentType,
                media.Size,
                media.CreatedAt
            )
        );
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var media = await _media.GetByIdAsync(id, cancellationToken);
        if (media is null)
            return Result.NotFound("Media not found.");

        await _storage.DeleteAsync(media.StoredPath, cancellationToken);
        _media.Remove(media);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
