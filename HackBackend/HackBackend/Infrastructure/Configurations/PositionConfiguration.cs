using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>
/// Схема должностей и линии подчинения.
/// </summary>
public class PositionConfiguration : IEntityTypeConfiguration<Position>
{
    /// <summary>
    /// Задаёт подразделение должности и вышестоящую должность.
    /// </summary>
    public void Configure(EntityTypeBuilder<Position> builder)
    {
        builder.ToTable("Positions");
        builder.HasKey(position => position.Id);
        builder.Property(position => position.Title).HasMaxLength(300).IsRequired();

        builder.HasOne(position => position.Department)
            .WithMany(department => department.Positions)
            .HasForeignKey(position => position.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(position => position.Parent)
            .WithMany(position => position.Subordinates)
            .HasForeignKey(position => position.ParentPositionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(position => new { position.DepartmentId, position.Title });
    }
}
