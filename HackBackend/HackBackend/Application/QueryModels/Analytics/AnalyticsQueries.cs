using Application.DTO;
using MediatR;

namespace Application.QueryModels.Analytics;

/// <summary>
/// Возвращает проект.
/// </summary>
public class GetAnalyticsProjectQuery : IRequest<AnalyticsProjectDto>
{
    /// <summary>
    /// Ключ проекта.
    /// </summary>
    public int ProjectId { get; set; }
}

/// <summary>
/// Возвращает проекты.
/// </summary>
public class ListAnalyticsProjectsQuery : IRequest<List<AnalyticsProjectDto>>;

/// <summary>
/// Возвращает редакцию.
/// </summary>
public class GetAnalyticsVersionQuery : IRequest<AnalyticsVersionDto>
{
    /// <summary>
    /// Ключ редакции.
    /// </summary>
    public int VersionId { get; set; }
}

/// <summary>
/// Возвращает редакции.
/// </summary>
public class ListAnalyticsVersionsQuery : IRequest<List<AnalyticsVersionDto>>;

/// <summary>
/// Возвращает прогон проверки.
/// </summary>
public class GetAnalyticsCheckQuery : IRequest<AnalyticsCheckDto>
{
    /// <summary>
    /// Ключ прогона.
    /// </summary>
    public int CheckId { get; set; }
}

/// <summary>
/// Возвращает прогоны проверки.
/// </summary>
public class ListAnalyticsChecksQuery : IRequest<List<AnalyticsCheckDto>>;

/// <summary>
/// Возвращает замечание.
/// </summary>
public class GetAnalyticsFindingQuery : IRequest<AnalyticsFindingDto>
{
    /// <summary>
    /// Ключ замечания.
    /// </summary>
    public int FindingId { get; set; }
}

/// <summary>
/// Возвращает замечания.
/// </summary>
public class ListAnalyticsFindingsQuery : IRequest<List<AnalyticsFindingDto>>;

/// <summary>
/// Возвращает паспорт прогона.
/// </summary>
public class GetAnalyticsExtractionQuery : IRequest<AnalyticsExtractionDto>
{
    /// <summary>
    /// Ключ прогона.
    /// </summary>
    public int CheckId { get; set; }
}

/// <summary>
/// Возвращает паспорта.
/// </summary>
public class ListAnalyticsExtractionsQuery : IRequest<List<AnalyticsExtractionDto>>;

/// <summary>
/// Возвращает решение.
/// </summary>
public class GetAnalyticsDecisionQuery : IRequest<AnalyticsDecisionDto>
{
    /// <summary>
    /// Ключ решения.
    /// </summary>
    public int DecisionId { get; set; }
}

/// <summary>
/// Возвращает решения.
/// </summary>
public class ListAnalyticsDecisionsQuery : IRequest<List<AnalyticsDecisionDto>>;
