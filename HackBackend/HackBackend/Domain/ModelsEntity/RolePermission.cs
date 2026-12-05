namespace Domain.ModelsEntity;

/// <summary>
/// Связь роли и права.
/// </summary>
public class RolePermission
{
    /// <summary>
    /// Идентификатор роли.
    /// </summary>
    public int RoleId { get; set; }

    /// <summary>
    /// Идентификатор права.
    /// </summary>
    public int PermissionId { get; set; }
}
