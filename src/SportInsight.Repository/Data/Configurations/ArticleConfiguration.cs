using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportInsight.Core.Entities;

namespace SportInsight.Repository.Data.Configurations;

public class ArticleConfiguration : IEntityTypeConfiguration<Article>
{
    public void Configure(EntityTypeBuilder<Article> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Title).IsRequired().HasMaxLength(300);
        builder.Property(a => a.Slug).IsRequired().HasMaxLength(320);
        builder.Property(a => a.Summary).HasMaxLength(1000);
        builder.Property(a => a.ContentMarkdown).IsRequired();
        builder.Property(a => a.CoverImageUrl).HasMaxLength(1000);

        builder.Property(a => a.Language).IsRequired().HasMaxLength(10);
        builder.HasIndex(a => new { a.Slug, a.Language }).IsUnique();
        builder.HasIndex(a => a.Status);
        builder.HasIndex(a => a.PublishedAt);
        builder.HasIndex(a => a.TranslationGroupId);
        builder.HasIndex(a => a.IsFeatured);

        builder
            .HasOne(a => a.Category)
            .WithMany(c => c.Articles)
            .HasForeignKey(a => a.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(a => a.Author)
            .WithMany(u => u.Articles)
            .HasForeignKey(a => a.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
