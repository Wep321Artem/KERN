namespace Domain.ModelsEntity;

/// <summary>
/// Одно замечание проверки комплекта.
/// </summary>
public class DocumentCheckFinding
{
    /// <summary>
    /// Идентификатор замечания.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Проверка, к которой относится замечание.
    /// </summary>
    public int CheckId { get; set; }

    /// <summary>
    /// Проверка комплекта.
    /// </summary>
    public DocumentCheck Check { get; set; } = null!;

    /// <summary>
    /// Вид замечания: missing, reference или header.
    /// </summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>
    /// Текст для пользователя.
    /// </summary>
    public string Message { get; set; } = string.Empty;
}
