namespace Domain.ModelsEntity;

/// <summary>
/// Роль и набор её прав.
/// </summary>
public class Role
{
    /// <summary>
    /// Идентификатор роли.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Системное имя роли.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Описание роли.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Права, выданные роли.
    /// </summary>
    public ICollection<Permission> Permissions { get; set; } = [];

    /// <summary>
    /// Пользователи с этой ролью.
    /// </summary>
    public ICollection<User> Users { get; set; } = [];
}
