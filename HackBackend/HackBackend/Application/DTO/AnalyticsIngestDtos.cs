namespace Application.DTO;

/// <summary>
/// Акт, который Python записывает в аналитическую базу после разбора индекса.
/// </summary>
public class AnalyticsIngestDto
{
    /// <summary>
    /// Владелец в рабочей базе.
    /// </summary>
    public int OwnerUserId { get; set; }

    /// <summary>
    /// Название проекта.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Имя PDF в архиве.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Отпечаток текста. Повтор с тем же отпечатком не создаёт вторую редакцию.
    /// </summary>
    public string FileHash { get; set; } = string.Empty;

    /// <summary>
    /// Карточка рабочей базы. 0, если акт есть только в индексе архива.
    /// </summary>
    public int SourceDocumentId { get; set; }

    /// <summary>
    /// Дата редакции, UTC. По ней строится месяц годового листа.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// text или scan_unreadable.
    /// </summary>
    public string ReadStatus { get; set; } = string.Empty;

    /// <summary>
    /// rules, model или both.
    /// </summary>
    public string Checker { get; set; } = string.Empty;

    /// <summary>
    /// ok, unavailable или not_used.
    /// </summary>
    public string ModelStatus { get; set; } = string.Empty;

    /// <summary>
    /// Тип акта.
    /// </summary>
    public string? ActType { get; set; }

    /// <summary>
    /// none, full или partial.
    /// </summary>
    public string RepealKind { get; set; } = "none";

    /// <summary>
    /// Есть условие софинансирования.
    /// </summary>
    public bool HasCofinancing { get; set; }

    /// <summary>
    /// Есть дата.
    /// </summary>
    public bool HasDate { get; set; }

    /// <summary>
    /// Есть номер.
    /// </summary>
    public bool HasNumber { get; set; }

    /// <summary>
    /// Есть место издания.
    /// </summary>
    public bool HasPlace { get; set; }

    /// <summary>
    /// Есть основание.
    /// </summary>
    public bool HasBasis { get; set; }

    /// <summary>
    /// Есть ФИО.
    /// </summary>
    public bool HasFio { get; set; }

    /// <summary>
    /// Есть должность.
    /// </summary>
    public bool HasPosition { get; set; }

    /// <summary>
    /// Есть подпись.
    /// </summary>
    public bool HasSignature { get; set; }

    /// <summary>
    /// Замечания прогона.
    /// </summary>
    public List<AnalyticsIngestFindingDto> Findings { get; set; } = [];

    /// <summary>
    /// Темы. Основная метка одна.
    /// </summary>
    public List<AnalyticsIngestTopicDto> Topics { get; set; } = [];

    /// <summary>
    /// Пункты распорядительной части.
    /// </summary>
    public List<AnalyticsIngestOperativeDto> OperativeItems { get; set; } = [];

    /// <summary>
    /// Суммы.
    /// </summary>
    public List<AnalyticsIngestAmountDto> Amounts { get; set; } = [];

    /// <summary>
    /// Источники финансирования.
    /// </summary>
    public List<AnalyticsIngestFundingDto> FundingSources { get; set; } = [];

    /// <summary>
    /// Адресаты.
    /// </summary>
    public List<AnalyticsIngestAddresseeDto> Addressees { get; set; } = [];
}

/// <summary>
/// Замечание внутри пакета записи.
/// </summary>
public class AnalyticsIngestFindingDto
{
    /// <summary>
    /// Код группы.
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// info, warn или critical.
    /// </summary>
    public string Severity { get; set; } = string.Empty;

    /// <summary>
    /// browser, rules или model.
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Текст.
    /// </summary>
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Тема акта.
/// </summary>
public class AnalyticsIngestTopicDto
{
    /// <summary>
    /// Подпись полосы.
    /// </summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// Основная тема для концентрации.
    /// </summary>
    public bool IsPrimary { get; set; }
}

/// <summary>
/// Пункт распорядительной части.
/// </summary>
public class AnalyticsIngestOperativeDto
{
    /// <summary>
    /// provision, assignment, measure_introduced или measure_cancelled.
    /// </summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>
    /// Формулировка.
    /// </summary>
    public string Text { get; set; } = string.Empty;
}

/// <summary>
/// Сумма акта.
/// </summary>
public class AnalyticsIngestAmountDto
{
    /// <summary>
    /// Величина.
    /// </summary>
    public decimal Value { get; set; }

    /// <summary>
    /// Валюта.
    /// </summary>
    public string Currency { get; set; } = string.Empty;

    /// <summary>
    /// Назначение.
    /// </summary>
    public string Purpose { get; set; } = string.Empty;
}

/// <summary>
/// Источник финансирования.
/// </summary>
public class AnalyticsIngestFundingDto
{
    /// <summary>
    /// Кто финансирует.
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Доля, если она указана.
    /// </summary>
    public decimal? Share { get; set; }
}

/// <summary>
/// Адресат.
/// </summary>
public class AnalyticsIngestAddresseeDto
{
    /// <summary>
    /// Как назван в акте.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// ministry, municipality или organization.
    /// </summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Групповое обращение.
    /// </summary>
    public bool IsGroup { get; set; }
}

/// <summary>
/// Результат записи акта.
/// </summary>
public class AnalyticsIngestResultDto
{
    /// <summary>
    /// Редакция.
    /// </summary>
    public int VersionId { get; set; }

    /// <summary>
    /// Прогон. 0, если такой отпечаток уже был.
    /// </summary>
    public int CheckId { get; set; }

    /// <summary>
    /// true, если строки созданы этим запросом.
    /// </summary>
    public bool Created { get; set; }
}

/// <summary>
/// Пакет метрик годового листа: дата акта, решения и суммы.
/// </summary>
public class AnalyticsMetricsBatchDto
{
    /// <summary>
    /// Акты одного запуска.
    /// </summary>
    public List<AnalyticsIngestDto> Items { get; set; } = [];
}

/// <summary>
/// Сколько актов пакета создано и сколько обновлено.
/// </summary>
public class AnalyticsMetricsResultDto
{
    /// <summary>
    /// Новые акты.
    /// </summary>
    public int Created { get; set; }

    /// <summary>
    /// Уже бывшие в базе, у них заменены дата, решения и суммы.
    /// </summary>
    public int Updated { get; set; }
}
