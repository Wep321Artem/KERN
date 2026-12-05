using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>
/// Схема проверки комплекта и её замечаний.
/// </summary>
public class DocumentCheckConfiguration : IEntityTypeConfiguration<DocumentCheck>
{
    /// <summary>
    /// Одна проверка на карточку.
    /// </summary>
    public void Configure(EntityTypeBuilder<DocumentCheck> builder)
    {
        builder.ToTable("DocumentChecks");
        builder.HasKey(check => check.Id);
        builder.Property(check => check.Summary).HasMaxLength(500).IsRequired();
        builder.Property(check => check.CreatedAt).IsRequired();
        builder.HasIndex(check => check.DocumentId).IsUnique();

        builder.HasOne(check => check.Document)
            .WithOne(marker => marker.Check)
            .HasForeignKey<DocumentCheck>(check => check.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
