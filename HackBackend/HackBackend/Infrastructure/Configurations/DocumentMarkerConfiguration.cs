using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>
/// Схема карточек документов для поиска по маркерам.
/// </summary>
public class DocumentMarkerConfiguration : IEntityTypeConfiguration<DocumentMarker>
{
    /// <summary>
    /// Задаёт текстовые маркеры без справочников и индексы для поиска.
    /// </summary>
    public void Configure(EntityTypeBuilder<DocumentMarker> builder)
    {
        builder.ToTable("DocumentMarkers");
        builder.HasKey(marker => marker.Id);

        builder.Property(marker => marker.FileName).HasMaxLength(500).IsRequired();
        builder.Property(marker => marker.Status).HasMaxLength(16).IsRequired();
        builder.Property(marker => marker.CreatedAt).IsRequired();

        builder.HasOne(marker => marker.User)
            .WithMany()
            .HasForeignKey(marker => marker.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(marker => marker.UserId);
        builder.HasIndex(marker => marker.CreatedAt);
        builder.Property(marker => marker.ReadingMethod).HasMaxLength(200);
        builder.Property(marker => marker.FileForm).HasMaxLength(200);
        builder.Property(marker => marker.ActLevel).HasMaxLength(200);
        builder.Property(marker => marker.HeaderAuthority).HasMaxLength(500);
        builder.Property(marker => marker.ActType).HasMaxLength(200);
        builder.Property(marker => marker.IdenticalFileHash).HasMaxLength(128);
        builder.Property(marker => marker.HeaderCheckNote).HasMaxLength(200);

        builder.HasIndex(marker => marker.FileName);
        builder.HasIndex(marker => marker.ActLevel);
        builder.HasIndex(marker => marker.HeaderAuthority);
        builder.HasIndex(marker => marker.ActType);
        builder.HasIndex(marker => marker.IdenticalFileHash);
    }
}
