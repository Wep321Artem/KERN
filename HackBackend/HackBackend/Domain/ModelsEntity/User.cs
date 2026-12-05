using System.Text.Json.Serialization;

namespace Domain.ModelsEntity;

/// <summary>
/// Учётная запись пользователя.
/// </summary>
public class User
{
    /// <summary>
    /// Идентификатор пользователя.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Отображаемое имя.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Email для входа.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Email в верхнем регистре для однозначного поиска.
    /// </summary>
    public string NormalizedEmail { get; set; } = string.Empty;

    /// <summary>
    /// Хеш пароля.
    /// </summary>
    [JsonIgnore]
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Признак активной учётной записи.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Дата создания в UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Идентификатор роли.
    /// </summary>
    public int RoleId { get; set; }

    /// <summary>
    /// Роль пользователя.
    /// </summary>
    public Role Role { get; set; } = null!;

    /// <summary>
    /// Назначения на должности. Одно может быть основным, остальные — исполнением обязанностей.
    /// </summary>
    public ICollection<PositionAssignment> Assignments { get; set; } = [];
}
