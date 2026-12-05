using Application.DTO;
using MediatR;

namespace Application.CommandModels.Analytics;

/// <summary>
/// Создаёт проект.
/// </summary>
public class CreateAnalyticsProjectCommand : IRequest<AnalyticsProjectDto>
{
    /// <summary>
    /// Данные проекта.
    /// </summary>
    public AnalyticsProjectDto Project { get; set; } = new();
}

/// <summary>
/// Обновляет проект.
/// </summary>
public class UpdateAnalyticsProjectCommand : IRequest<AnalyticsProjectDto>
{
    /// <summary>
    /// Данные проекта.
    /// </summary>
    public AnalyticsProjectDto Project { get; set; } = new();
}

/// <summary>
/// Удаляет проект.
/// </summary>
public class DeleteAnalyticsProjectCommand : IRequest
{
    /// <summary>
    /// Ключ проекта.
    /// </summary>
    public int ProjectId { get; set; }
}

/// <summary>
/// Создаёт редакцию.
/// </summary>
public class CreateAnalyticsVersionCommand : IRequest<AnalyticsVersionDto>
{
    /// <summary>
    /// Данные редакции.
    /// </summary>
    public AnalyticsVersionDto Version { get; set; } = new();
}

/// <summary>
/// Обновляет редакцию.
/// </summary>
public class UpdateAnalyticsVersionCommand : IRequest<AnalyticsVersionDto>
{
    /// <summary>
    /// Данные редакции.
    /// </summary>
    public AnalyticsVersionDto Version { get; set; } = new();
}

/// <summary>
/// Удаляет редакцию.
/// </summary>
public class DeleteAnalyticsVersionCommand : IRequest
{
    /// <summary>
    /// Ключ редакции.
    /// </summary>
    public int VersionId { get; set; }
}

/// <summary>
/// Создаёт прогон проверки.
/// </summary>
public class CreateAnalyticsCheckCommand : IRequest<AnalyticsCheckDto>
{
    /// <summary>
    /// Данные прогона.
    /// </summary>
    public AnalyticsCheckDto Check { get; set; } = new();
}

/// <summary>
/// Обновляет прогон проверки.
/// </summary>
public class UpdateAnalyticsCheckCommand : IRequest<AnalyticsCheckDto>
{
    /// <summary>
    /// Данные прогона.
    /// </summary>
    public AnalyticsCheckDto Check { get; set; } = new();
}

/// <summary>
/// Удаляет прогон проверки.
/// </summary>
public class DeleteAnalyticsCheckCommand : IRequest
{
    /// <summary>
    /// Ключ прогона.
    /// </summary>
    public int CheckId { get; set; }
}

/// <summary>
/// Создаёт замечание.
/// </summary>
public class CreateAnalyticsFindingCommand : IRequest<AnalyticsFindingDto>
{
    /// <summary>
    /// Данные замечания.
    /// </summary>
    public AnalyticsFindingDto Finding { get; set; } = new();
}

/// <summary>
/// Обновляет замечание.
/// </summary>
public class UpdateAnalyticsFindingCommand : IRequest<AnalyticsFindingDto>
{
    /// <summary>
    /// Данные замечания.
    /// </summary>
    public AnalyticsFindingDto Finding { get; set; } = new();
}

/// <summary>
/// Удаляет замечание.
/// </summary>
public class DeleteAnalyticsFindingCommand : IRequest
{
    /// <summary>
    /// Ключ замечания.
    /// </summary>
    public int FindingId { get; set; }
}

/// <summary>
/// Создаёт паспорт прогона.
/// </summary>
public class CreateAnalyticsExtractionCommand : IRequest<AnalyticsExtractionDto>
{
    /// <summary>
    /// Данные паспорта.
    /// </summary>
    public AnalyticsExtractionDto Extraction { get; set; } = new();
}

/// <summary>
/// Обновляет паспорт прогона.
/// </summary>
public class UpdateAnalyticsExtractionCommand : IRequest<AnalyticsExtractionDto>
{
    /// <summary>
    /// Данные паспорта.
    /// </summary>
    public AnalyticsExtractionDto Extraction { get; set; } = new();
}

/// <summary>
/// Удаляет паспорт прогона.
/// </summary>
public class DeleteAnalyticsExtractionCommand : IRequest
{
    /// <summary>
    /// Ключ прогона.
    /// </summary>
    public int CheckId { get; set; }
}

/// <summary>
/// Создаёт решение.
/// </summary>
public class CreateAnalyticsDecisionCommand : IRequest<AnalyticsDecisionDto>
{
    /// <summary>
    /// Данные решения.
    /// </summary>
    public AnalyticsDecisionDto Decision { get; set; } = new();
}

/// <summary>
/// Обновляет решение.
/// </summary>
public class UpdateAnalyticsDecisionCommand : IRequest<AnalyticsDecisionDto>
{
    /// <summary>
    /// Данные решения.
    /// </summary>
    public AnalyticsDecisionDto Decision { get; set; } = new();
}

/// <summary>
/// Удаляет решение.
/// </summary>
public class DeleteAnalyticsDecisionCommand : IRequest
{
    /// <summary>
    /// Ключ решения.
    /// </summary>
    public int DecisionId { get; set; }
}

/// <summary>
/// Записывает разобранный акт в витрину.
/// </summary>
public class IngestAnalyticsCommand : IRequest<AnalyticsIngestResultDto>
{
    /// <summary>
    /// Пакет акта.
    /// </summary>
    public AnalyticsIngestDto Report { get; set; } = new();
}

/// <summary>
/// Записывает метрики нескольких актов.
/// </summary>
public class SaveAnalyticsMetricsCommand : IRequest<AnalyticsMetricsResultDto>
{
    /// <summary>
    /// Акты.
    /// </summary>
    public List<AnalyticsIngestDto> Items { get; set; } = [];
}
