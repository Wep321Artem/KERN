using System.ComponentModel;

namespace Domain.Enum;

/// <summary>
/// Роли пользователей.
/// </summary>
public enum RoleName
{
    /// <summary>
    /// Администратор.
    /// </summary>
    [Description("Администратор")]
    Admin = 1,

    /// <summary>
    /// Обычный пользователь.
    /// </summary>
    [Description("Пользователь")]
    User = 2
}
