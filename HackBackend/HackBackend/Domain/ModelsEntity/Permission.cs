namespace Domain.ModelsEntity;

/// <summary>
/// Отдельное право доступа.
/// </summary>
public class Permission
{
    /// <summary>
    /// Идентификатор права.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Системное имя права.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Роли, у которых есть это право.
    /// </summary>
    public ICollection<Role> Roles { get; set; } = [];
}
