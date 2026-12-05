using Domain.Enum;
using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>
/// Схема прав и начальный справочник.
/// </summary>
public class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    /// <summary>
    /// Задаёт ключ и заполняет права из перечисления.
    /// </summary>
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("Permissions");
        builder.HasKey(permission => permission.Id);
        builder.Property(permission => permission.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(permission => permission.Name).IsUnique();

        builder.HasData(Enum.GetValues<PermissionName>().Select(permission => new
        {
            Id = (int)permission,
            Name = permission.ToString()
        }));
    }
}
