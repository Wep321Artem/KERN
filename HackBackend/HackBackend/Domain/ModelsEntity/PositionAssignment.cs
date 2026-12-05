namespace Domain.ModelsEntity;

/// <summary>
/// Назначение пользователя на должность. Связь многие-ко-многим: человек может занимать несколько должностей.
/// </summary>
public class PositionAssignment
{
    /// <summary>
    /// Идентификатор назначения.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Должность.
    /// </summary>
    public int PositionId { get; set; }

    /// <summary>
    /// Должность.
    /// </summary>
    public Position Position { get; set; } = null!;

    /// <summary>
    /// Пользователь.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Пользователь.
    /// </summary>
    public User User { get; set; } = null!;

    /// <summary>
    /// Основное место. Остальные активные назначения — исполнение обязанностей.
    /// </summary>
    public bool IsPrimary { get; set; }

    /// <summary>
    /// Дата назначения в UTC.
    /// </summary>
    public DateTime AssignedAt { get; set; }

    /// <summary>
    /// Дата снятия с должности. Пусто, пока назначение действует.
    /// </summary>
    public DateTime? ReleasedAt { get; set; }
}
