using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportInsight.Core.Entities;

namespace SportInsight.Repository.Data.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Name).IsRequired().HasMaxLength(150);
        builder.Property(c => c.Slug).IsRequired().HasMaxLength(170);
        builder.Property(c => c.Description).HasMaxLength(500);
        builder.Property(c => c.Language).IsRequired().HasMaxLength(10);
        builder.HasIndex(c => new { c.Slug, c.Language }).IsUnique();
    }
}
