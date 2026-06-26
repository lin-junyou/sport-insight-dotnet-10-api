using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportInsight.Core.Entities;

namespace SportInsight.Repository.Data.Configurations;

public class MediaFileConfiguration : IEntityTypeConfiguration<MediaFile>
{
    public void Configure(EntityTypeBuilder<MediaFile> builder)
    {
        builder.HasKey(m => m.Id);
        builder.Property(m => m.FileName).IsRequired().HasMaxLength(300);
        builder.Property(m => m.StoredPath).IsRequired().HasMaxLength(1000);
        builder.Property(m => m.StorageKey).IsRequired().HasMaxLength(1000);
        builder.Property(m => m.ContentType).IsRequired().HasMaxLength(150);

        builder
            .HasOne(m => m.UploadedBy)
            .WithMany()
            .HasForeignKey(m => m.UploadedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Token).IsRequired().HasMaxLength(200);
        builder.HasIndex(r => r.Token);

        builder
            .HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(r => r.IsActive);
    }
}
