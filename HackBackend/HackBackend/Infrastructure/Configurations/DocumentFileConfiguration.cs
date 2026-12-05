using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>
/// Схема файла PDF у карточки документа.
/// </summary>
public class DocumentFileConfiguration : IEntityTypeConfiguration<DocumentFile>
{
    /// <summary>
    /// Файл хранится отдельно от карточки, чтобы список не читал байты.
    /// </summary>
    public void Configure(EntityTypeBuilder<DocumentFile> builder)
    {
        builder.ToTable("DocumentFiles");
        builder.HasKey(file => file.DocumentId);
        builder.Property(file => file.Content).IsRequired();

        builder.HasOne(file => file.Document)
            .WithOne(marker => marker.File)
            .HasForeignKey<DocumentFile>(file => file.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
