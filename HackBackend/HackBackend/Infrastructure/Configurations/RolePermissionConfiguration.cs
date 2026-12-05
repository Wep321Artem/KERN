using Domain.Enum;
using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>
/// Начальная матрица прав для администратора и обычного пользователя.
/// </summary>
public class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    /// <summary>
    /// Задаёт составной ключ и заполняет связь ролей с правами.
    /// </summary>
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("RolePermissions");
        builder.HasKey(link => new { link.RoleId, link.PermissionId });
        builder.HasData(DefaultLinks());
    }

    /// <summary>
    /// Возвращает права администратора и обычного пользователя.
    /// </summary>
    private static RolePermission[] DefaultLinks()
    {
        var matrix = new Dictionary<RoleName, PermissionName[]>
        {
            [RoleName.User] = [PermissionName.Profile],
            [RoleName.Admin] =
            [
                PermissionName.Profile,
                PermissionName.UsersRead,
                PermissionName.UsersManage,
                PermissionName.Admin
            ]
        };

        return matrix
            .SelectMany(pair => pair.Value.Select(permission => new RolePermission
            {
                RoleId = (int)pair.Key,
                PermissionId = (int)permission
            }))
            .ToArray();
    }
}
