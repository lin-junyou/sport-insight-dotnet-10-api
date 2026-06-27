using SportInsight.Core.Common;
using SportInsight.Core.DTOs.Tags;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Core.Interfaces.Services;

namespace SportInsight.Service.Services;

public class TagService : ITagService
{
    private readonly ITagRepository _tags;
    private readonly IUnitOfWork _unitOfWork;

    public TagService(ITagRepository tags, IUnitOfWork unitOfWork)
    {
        _tags = tags;
        _unitOfWork = unitOfWork;
    }

    public Task<IReadOnlyList<TagListItemDto>> GetAllAsync(
        string? language = null,
        CancellationToken cancellationToken = default
    ) => _tags.GetAllAsync(language, cancellationToken);

    public Task<IReadOnlyList<TagListItemDto>> GetPopularAsync(
        int take,
        string? language = null,
        CancellationToken cancellationToken = default
    ) => _tags.GetPopularAsync(Math.Clamp(take, 1, 50), language, cancellationToken);

    public async Task<Result<TagListItemDto>> CreateAsync(
        CreateTagRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var slug = Slug.Generate(request.Name);
        if (await _tags.SlugExistsAsync(slug, request.Language, null, cancellationToken))
            return Result<TagListItemDto>.Conflict("A tag with a similar name already exists.");

        var tag = new Tag
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Slug = slug,
            Language = request.Language,
        };
        await _tags.AddAsync(tag, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<TagListItemDto>.Success(
            new TagListItemDto(tag.Id, tag.Name, tag.Slug, 0, tag.Language)
        );
    }

    public async Task<Result<TagListItemDto>> UpdateAsync(
        Guid id,
        UpdateTagRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var tag = await _tags.GetByIdAsync(id, cancellationToken);
        if (tag is null)
            return Result<TagListItemDto>.NotFound("Tag not found.");

        var slug = Slug.Generate(request.Name);
        if (await _tags.SlugExistsAsync(slug, request.Language, id, cancellationToken))
            return Result<TagListItemDto>.Conflict("A tag with a similar name already exists.");

        tag.Name = request.Name.Trim();
        tag.Slug = slug;
        tag.Language = request.Language;
        _tags.Update(tag);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<TagListItemDto>.Success(
            new TagListItemDto(tag.Id, tag.Name, tag.Slug, 0, tag.Language)
        );
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tag = await _tags.GetByIdAsync(id, cancellationToken);
        if (tag is null)
            return Result.NotFound("Tag not found.");

        _tags.Remove(tag);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
