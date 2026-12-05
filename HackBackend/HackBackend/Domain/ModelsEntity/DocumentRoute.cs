namespace Domain.ModelsEntity;

/// <summary>
/// Сохранённая схема маршрута учреждения. В базе одна строка, граф лежит в JSON.
/// </summary>
public class DocumentRoute
{
    /// <summary>
    /// Идентификатор строки.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Граф ролей, узлов и передач.
    /// </summary>
    public string Payload { get; set; } = string.Empty;

    /// <summary>
    /// Момент последнего сохранения в UTC.
    /// </summary>
    public DateTime UpdatedAt { get; set; }
}
