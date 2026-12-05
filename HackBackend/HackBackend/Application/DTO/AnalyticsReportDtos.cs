namespace Application.DTO;

/// <summary>
/// Точка графика: подпись и число.
/// </summary>
public class AnalyticsReportPointDto
{
    /// <summary>
    /// Код или месяц. Месяц в виде 2025-03.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Подпись для оси и легенды.
    /// </summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// Число актов, решений, сумм или действий.
    /// </summary>
    public int Count { get; set; }
}

/// <summary>
/// Сколько актов вышло.
/// </summary>
public class AnalyticsActReportDto
{
    /// <summary>
    /// Год отбора. Пусто, если отданы все годы.
    /// </summary>
    public int? Year { get; set; }

    /// <summary>
    /// Акты, у которых дата прочитана из шапки.
    /// </summary>
    public int Total { get; set; }

    /// <summary>
    /// Акты без даты в шапке. В график месяцев не входят.
    /// </summary>
    public int WithoutDate { get; set; }

    /// <summary>
    /// Выпуск по месяцам.
    /// </summary>
    public List<AnalyticsReportPointDto> ByMonth { get; set; } = [];

    /// <summary>
    /// Выпуск по типу акта.
    /// </summary>
    public List<AnalyticsReportPointDto> ByType { get; set; } = [];

    /// <summary>
    /// Строки таблицы и выгрузки в Excel.
    /// </summary>
    public List<AnalyticsActRowDto> Rows { get; set; } = [];
}

/// <summary>
/// Один акт для таблицы.
/// </summary>
public class AnalyticsActRowDto
{
    /// <summary>
    /// Имя PDF.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Дата акта, UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Постановление, распоряжение или приказ.
    /// </summary>
    public string? ActType { get; set; }

    /// <summary>
    /// Дата взята из шапки, а не подставлена из имени файла.
    /// </summary>
    public bool HasDate { get; set; }
}

/// <summary>
/// Какие решения приняты.
/// </summary>
public class AnalyticsDecisionReportDto
{
    /// <summary>
    /// Год отбора.
    /// </summary>
    public int? Year { get; set; }

    /// <summary>
    /// Число пунктов, не актов.
    /// </summary>
    public int Total { get; set; }

    /// <summary>
    /// Пункты по виду.
    /// </summary>
    public List<AnalyticsReportPointDto> ByKind { get; set; } = [];

    /// <summary>
    /// Строки таблицы и выгрузки в Excel.
    /// </summary>
    public List<AnalyticsDecisionRowDto> Rows { get; set; } = [];
}

/// <summary>
/// Один пункт решения.
/// </summary>
public class AnalyticsDecisionRowDto
{
    /// <summary>
    /// Имя PDF.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// provision, assignment, measure_introduced или measure_cancelled.
    /// </summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>
    /// Подпись вида.
    /// </summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// Формулировка из акта.
    /// </summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Дата акта, UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Какие суммы названы.
/// </summary>
public class AnalyticsAmountReportDto
{
    /// <summary>
    /// Год отбора.
    /// </summary>
    public int? Year { get; set; }

    /// <summary>
    /// Сколько сумм названо.
    /// </summary>
    public int Total { get; set; }

    /// <summary>
    /// Сколько сумм названо в каждом месяце. Это число строк, не рубли.
    /// </summary>
    public List<AnalyticsReportPointDto> ByMonth { get; set; } = [];

    /// <summary>
    /// Строки таблицы и выгрузки в Excel.
    /// </summary>
    public List<AnalyticsAmountRowDto> Rows { get; set; } = [];
}

/// <summary>
/// Одна названная сумма.
/// </summary>
public class AnalyticsAmountRowDto
{
    /// <summary>
    /// Имя PDF.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Сумма в рублях.
    /// </summary>
    public decimal Value { get; set; }

    /// <summary>
    /// Валюта.
    /// </summary>
    public string Currency { get; set; } = string.Empty;

    /// <summary>
    /// Фрагмент текста, откуда взята сумма.
    /// </summary>
    public string Purpose { get; set; } = string.Empty;

    /// <summary>
    /// Дата акта, UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Что сделали пользователи с документами.
/// </summary>
public class AnalyticsActivityReportDto
{
    /// <summary>
    /// Год отбора.
    /// </summary>
    public int? Year { get; set; }

    /// <summary>
    /// Число действий.
    /// </summary>
    public int Total { get; set; }

    /// <summary>
    /// Действия по типу.
    /// </summary>
    public List<AnalyticsReportPointDto> ByAction { get; set; } = [];

    /// <summary>
    /// Сколько действий у каждого пользователя.
    /// </summary>
    public List<AnalyticsReportPointDto> ByUser { get; set; } = [];

    /// <summary>
    /// Строки таблицы и выгрузки в Excel.
    /// </summary>
    public List<AnalyticsActivityRowDto> Rows { get; set; } = [];
}

/// <summary>
/// Одно действие пользователя.
/// </summary>
public class AnalyticsActivityRowDto
{
    /// <summary>
    /// Пользователь рабочей базы.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Имя пользователя.
    /// </summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>
    /// Имя документа.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// create, edit или delete.
    /// </summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>
    /// Подпись действия.
    /// </summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// Когда произошло, UTC.
    /// </summary>
    public DateTime OccurredAt { get; set; }
}
