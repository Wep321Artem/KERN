namespace Domain.Analytics;

/// <summary>
/// Допустимые значения полей аналитики, по которым строятся графики.
/// </summary>
public static class AnalyticsValues
{
    /// <summary>
    /// Кто выполнял проверку.
    /// </summary>
    public static readonly string[] Checkers = ["rules", "model", "both"];

    /// <summary>
    /// Доступность модели в прогоне.
    /// </summary>
    public static readonly string[] ModelStatuses = ["ok", "unavailable", "not_used"];

    /// <summary>
    /// Важность замечания.
    /// </summary>
    public static readonly string[] Severities = ["info", "warn", "critical"];

    /// <summary>
    /// Откуда взялось замечание.
    /// </summary>
    public static readonly string[] FindingSources = ["browser", "rules", "model"];

    /// <summary>
    /// Удалось ли прочитать файл.
    /// </summary>
    public static readonly string[] ReadStatuses = ["text", "scan_unreadable"];

    /// <summary>
    /// Решение согласующего.
    /// </summary>
    public static readonly string[] Decisions = ["pass", "reject", "return"];

    /// <summary>
    /// Вид решения в распорядительной части.
    /// </summary>
    public static readonly string[] OperativeKinds = ["provision", "assignment", "measure_introduced", "measure_cancelled"];

    /// <summary>
    /// Группа адресата.
    /// </summary>
    public static readonly string[] Audiences = ["ministry", "municipality", "organization"];

    /// <summary>
    /// Как подтверждена подпись.
    /// </summary>
    public static readonly string[] SignatureStatuses = ["confirmed", "electronic", "unknown"];

    /// <summary>
    /// Отмена прежнего акта.
    /// </summary>
    public static readonly string[] RepealKinds = ["none", "full", "partial"];

    /// <summary>
    /// Действие пользователя с документом: создание, правка, удаление.
    /// </summary>
    public static readonly string[] UserActions = ["create", "edit", "delete"];
}
