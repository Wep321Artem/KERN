using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>
/// Схема одного черновика на пользователя.
/// </summary>
public class DraftConfiguration : IEntityTypeConfiguration<Draft>
{
    /// <summary>
    /// Задаёт имя, разметку и уникального владельца.
    /// </summary>
    public void Configure(EntityTypeBuilder<Draft> builder)
    {
        builder.ToTable("Drafts");
        builder.HasKey(draft => draft.Id);
        builder.Property(draft => draft.FileName).HasMaxLength(500).IsRequired();
        builder.Property(draft => draft.Html).IsRequired();
        builder.Property(draft => draft.UpdatedAt).IsRequired();
        builder.HasIndex(draft => draft.UserId).IsUnique();

        builder.HasOne(draft => draft.User)
            .WithMany()
            .HasForeignKey(draft => draft.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
