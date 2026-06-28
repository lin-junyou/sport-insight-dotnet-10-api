using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportInsight.Core.Entities;

namespace SportInsight.Repository.Data.Configurations;

public class AnonymousLikeConfiguration : IEntityTypeConfiguration<AnonymousLike>
{
    public void Configure(EntityTypeBuilder<AnonymousLike> builder)
    {
        builder.HasKey(l => l.Id);

        builder.Property(l => l.IpHash).HasMaxLength(64).IsRequired();

        builder.HasIndex(l => new { l.ArticleId, l.IpHash }).IsUnique();

        builder
            .HasOne(l => l.Article)
            .WithMany(a => a.AnonymousLikeRows)
            .HasForeignKey(l => l.ArticleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
