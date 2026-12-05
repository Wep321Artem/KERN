namespace Application.DTO;

/// <summary>
/// Проект аналитики.
/// </summary>
public class AnalyticsProjectDto
{
    /// <summary>
    /// Ключ проекта. При создании можно не передавать.
    /// </summary>
    public int ProjectId { get; set; }

    /// <summary>
    /// Владелец в рабочей базе.
    /// </summary>
    public int OwnerUserId { get; set; }

    /// <summary>
    /// Название.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Дата открытия, UTC.
    /// </summary>
    public DateTime OpenedAt { get; set; }
}

/// <summary>
/// Редакция проекта.
/// </summary>
public class AnalyticsVersionDto
{
    /// <summary>
    /// Ключ редакции. При создании можно не передавать.
    /// </summary>
    public int VersionId { get; set; }

    /// <summary>
    /// Проект.
    /// </summary>
    public int ProjectId { get; set; }

    /// <summary>
    /// Карточка рабочей базы.
    /// </summary>
    public int SourceDocumentId { get; set; }

    /// <summary>
    /// Номер редакции.
    /// </summary>
    public int VersionNo { get; set; }

    /// <summary>
    /// Имя файла.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Отпечаток файла.
    /// </summary>
    public string FileHash { get; set; } = string.Empty;

    /// <summary>
    /// Дата редакции, UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Прогон проверки.
/// </summary>
public class AnalyticsCheckDto
{
    /// <summary>
    /// Ключ прогона. При создании можно не передавать.
    /// </summary>
    public int CheckId { get; set; }

    /// <summary>
    /// Редакция.
    /// </summary>
    public int VersionId { get; set; }

    /// <summary>
    /// Время окончания, UTC.
    /// </summary>
    public DateTime CheckedAt { get; set; }

    /// <summary>
    /// rules, model или both.
    /// </summary>
    public string Checker { get; set; } = string.Empty;

    /// <summary>
    /// ok, unavailable или not_used.
    /// </summary>
    public string ModelStatus { get; set; } = string.Empty;

    /// <summary>
    /// Число замечаний.
    /// </summary>
    public int FindingCount { get; set; }

    /// <summary>
    /// Число критичных замечаний.
    /// </summary>
    public int CriticalCount { get; set; }

    /// <summary>
    /// Есть хотя бы одно замечание.
    /// </summary>
    public bool HasFinding { get; set; }

    /// <summary>
    /// Есть критичное замечание.
    /// </summary>
    public bool HasCritical { get; set; }
}

/// <summary>
/// Замечание прогона.
/// </summary>
public class AnalyticsFindingDto
{
    /// <summary>
    /// Ключ замечания. При создании можно не передавать.
    /// </summary>
    public int FindingId { get; set; }

    /// <summary>
    /// Прогон.
    /// </summary>
    public int CheckId { get; set; }

    /// <summary>
    /// Код вида ошибки.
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
/// Паспорт прогона.
/// </summary>
public class AnalyticsExtractionDto
{
    /// <summary>
    /// Прогон. Он же ключ паспорта.
    /// </summary>
    public int CheckId { get; set; }

    /// <summary>
    /// Тип акта.
    /// </summary>
    public string? ActType { get; set; }

    /// <summary>
    /// Формула вступления в силу.
    /// </summary>
    public string? EffectiveText { get; set; }

    /// <summary>
    /// Дата вступления в силу.
    /// </summary>
    public DateOnly? EffectiveOn { get; set; }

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
    /// ФИО подписанта.
    /// </summary>
    public string? SignerName { get; set; }

    /// <summary>
    /// Должность подписанта.
    /// </summary>
    public string? SignerPosition { get; set; }

    /// <summary>
    /// confirmed, electronic или unknown.
    /// </summary>
    public string? SignatureStatus { get; set; }

    /// <summary>
    /// none, full или partial.
    /// </summary>
    public string RepealKind { get; set; } = "none";

    /// <summary>
    /// Есть условие софинансирования.
    /// </summary>
    public bool HasCofinancing { get; set; }

    /// <summary>
    /// Есть дата документа.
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
    /// text или scan_unreadable.
    /// </summary>
    public string ReadStatus { get; set; } = string.Empty;
}

/// <summary>
/// Решение согласующего.
/// </summary>
public class AnalyticsDecisionDto
{
    /// <summary>
    /// Ключ решения. При создании можно не передавать.
    /// </summary>
    public int DecisionId { get; set; }

    /// <summary>
    /// Проект.
    /// </summary>
    public int ProjectId { get; set; }

    /// <summary>
    /// Редакция.
    /// </summary>
    public int VersionId { get; set; }

    /// <summary>
    /// Кто решил.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Роль на схеме маршрута.
    /// </summary>
    public string? RouteRoleId { get; set; }

    /// <summary>
    /// Время решения, UTC.
    /// </summary>
    public DateTime DecidedAt { get; set; }

    /// <summary>
    /// pass, reject или return.
    /// </summary>
    public string Decision { get; set; } = string.Empty;
}
