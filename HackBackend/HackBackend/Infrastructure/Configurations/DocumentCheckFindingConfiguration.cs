using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>
/// Схема замечания проверки комплекта.
/// </summary>
public class DocumentCheckFindingConfiguration : IEntityTypeConfiguration<DocumentCheckFinding>
{
    /// <summary>
    /// Задаёт вид и текст замечания.
    /// </summary>
    public void Configure(EntityTypeBuilder<DocumentCheckFinding> builder)
    {
        builder.ToTable("DocumentCheckFindings");
        builder.HasKey(finding => finding.Id);
        builder.Property(finding => finding.Kind).HasMaxLength(32).IsRequired();
        builder.Property(finding => finding.Message).HasMaxLength(500).IsRequired();

        builder.HasOne(finding => finding.Check)
            .WithMany(check => check.Findings)
            .HasForeignKey(finding => finding.CheckId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
