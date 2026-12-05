namespace Domain.Enum;

/// <summary>
/// Права доступа. Имена совпадают со значениями, которые попадают в базу.
/// </summary>
public enum PermissionName
{
    /// <summary>
    /// Просмотр своего профиля.
    /// </summary>
    Profile = 1,

    /// <summary>
    /// Просмотр пользователей.
    /// </summary>
    UsersRead = 2,

    /// <summary>
    /// Создание и изменение пользователей.
    /// </summary>
    UsersManage = 3,

    /// <summary>
    /// Разделы, доступные только администратору.
    /// </summary>
    Admin = 4
}
