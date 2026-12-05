namespace Domain.Analytics;

/// <summary>
/// Действие пользователя с документом: создание, правка или удаление.
/// </summary>
public class FactUserActivity
{
    /// <summary>
    /// Ключ строки.
    /// </summary>
    public int ActivityId { get; set; }

    /// <summary>
    /// Пользователь рабочей базы. Внешней связи нет: это другая база.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Имя документа, с которым работали.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// create, edit или delete.
    /// </summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>
    /// Когда произошло действие, UTC.
    /// </summary>
    public DateTime OccurredAt { get; set; }
}
