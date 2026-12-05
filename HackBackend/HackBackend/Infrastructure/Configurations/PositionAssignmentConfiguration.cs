using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>
/// Схема назначений пользователей на должности.
/// </summary>
public class PositionAssignmentConfiguration : IEntityTypeConfiguration<PositionAssignment>
{
    /// <summary>
    /// Задаёт связь многие-ко-многим и запрещает два действующих назначения на ту же должность.
    /// </summary>
    public void Configure(EntityTypeBuilder<PositionAssignment> builder)
    {
        builder.ToTable("PositionAssignments");
        builder.HasKey(assignment => assignment.Id);

        builder.HasOne(assignment => assignment.Position)
            .WithMany(position => position.Assignments)
            .HasForeignKey(assignment => assignment.PositionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(assignment => assignment.User)
            .WithMany(user => user.Assignments)
            .HasForeignKey(assignment => assignment.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(assignment => new { assignment.PositionId, assignment.UserId })
            .IsUnique()
            .HasFilter("\"ReleasedAt\" IS NULL");
    }
}
