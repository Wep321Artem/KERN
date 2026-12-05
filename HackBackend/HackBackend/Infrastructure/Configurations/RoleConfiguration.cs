using System.ComponentModel;
using System.Reflection;
using Domain.Enum;
using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>
/// Схема ролей и начальный набор Admin и User.
/// </summary>
public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    /// <summary>
    /// Задаёт связь роли с правами и заполняет справочник ролей.
    /// </summary>
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");
        builder.HasKey(role => role.Id);
        builder.Property(role => role.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(role => role.Name).IsUnique();

        builder.HasMany(role => role.Permissions)
            .WithMany(permission => permission.Roles)
            .UsingEntity<RolePermission>(
                right => right.HasOne<Permission>().WithMany().HasForeignKey(link => link.PermissionId),
                left => left.HasOne<Role>().WithMany().HasForeignKey(link => link.RoleId));

        builder.HasData(Enum.GetValues<RoleName>().Select(role => new
        {
            Id = (int)role,
            Name = role.ToString(),
            Description = role.GetType().GetField(role.ToString())?.GetCustomAttribute<DescriptionAttribute>()?.Description
        }));
    }
}
