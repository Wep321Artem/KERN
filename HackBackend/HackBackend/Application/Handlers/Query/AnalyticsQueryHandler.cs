using Application.DTO;
using Application.Mapping;
using Application.QueryModels.Analytics;
using Application.ServicesAbstractions;
using MediatR;

namespace Application.Handlers.Query;

/// <summary>
/// Читает аналитику и переводит модели в DTO.
/// </summary>
public class AnalyticsQueryHandler(IAnalyticsService analytics) :
    IRequestHandler<GetAnalyticsProjectQuery, AnalyticsProjectDto>,
    IRequestHandler<ListAnalyticsProjectsQuery, List<AnalyticsProjectDto>>,
    IRequestHandler<GetAnalyticsVersionQuery, AnalyticsVersionDto>,
    IRequestHandler<ListAnalyticsVersionsQuery, List<AnalyticsVersionDto>>,
    IRequestHandler<GetAnalyticsCheckQuery, AnalyticsCheckDto>,
    IRequestHandler<ListAnalyticsChecksQuery, List<AnalyticsCheckDto>>,
    IRequestHandler<GetAnalyticsFindingQuery, AnalyticsFindingDto>,
    IRequestHandler<ListAnalyticsFindingsQuery, List<AnalyticsFindingDto>>,
    IRequestHandler<GetAnalyticsExtractionQuery, AnalyticsExtractionDto>,
    IRequestHandler<ListAnalyticsExtractionsQuery, List<AnalyticsExtractionDto>>,
    IRequestHandler<GetAnalyticsDecisionQuery, AnalyticsDecisionDto>,
    IRequestHandler<ListAnalyticsDecisionsQuery, List<AnalyticsDecisionDto>>
{
    /// <summary>
    /// Возвращает проект.
    /// </summary>
    public async Task<AnalyticsProjectDto> Handle(GetAnalyticsProjectQuery request, CancellationToken cancellationToken)
        => AnalyticsMapper.ToProjectDto(await analytics.GetProjectAsync(request.ProjectId, cancellationToken));

    /// <summary>
    /// Возвращает проекты.
    /// </summary>
    public async Task<List<AnalyticsProjectDto>> Handle(ListAnalyticsProjectsQuery request, CancellationToken cancellationToken)
        => (await analytics.ListProjectsAsync(cancellationToken)).Select(AnalyticsMapper.ToProjectDto).ToList();

    /// <summary>
    /// Возвращает редакцию.
    /// </summary>
    public async Task<AnalyticsVersionDto> Handle(GetAnalyticsVersionQuery request, CancellationToken cancellationToken)
        => AnalyticsMapper.ToVersionDto(await analytics.GetVersionAsync(request.VersionId, cancellationToken));

    /// <summary>
    /// Возвращает редакции.
    /// </summary>
    public async Task<List<AnalyticsVersionDto>> Handle(ListAnalyticsVersionsQuery request, CancellationToken cancellationToken)
        => (await analytics.ListVersionsAsync(cancellationToken)).Select(AnalyticsMapper.ToVersionDto).ToList();

    /// <summary>
    /// Возвращает прогон.
    /// </summary>
    public async Task<AnalyticsCheckDto> Handle(GetAnalyticsCheckQuery request, CancellationToken cancellationToken)
        => AnalyticsMapper.ToCheckDto(await analytics.GetCheckAsync(request.CheckId, cancellationToken));

    /// <summary>
    /// Возвращает прогоны.
    /// </summary>
    public async Task<List<AnalyticsCheckDto>> Handle(ListAnalyticsChecksQuery request, CancellationToken cancellationToken)
        => (await analytics.ListChecksAsync(cancellationToken)).Select(AnalyticsMapper.ToCheckDto).ToList();

    /// <summary>
    /// Возвращает замечание.
    /// </summary>
    public async Task<AnalyticsFindingDto> Handle(GetAnalyticsFindingQuery request, CancellationToken cancellationToken)
        => AnalyticsMapper.ToFindingDto(await analytics.GetFindingAsync(request.FindingId, cancellationToken));

    /// <summary>
    /// Возвращает замечания.
    /// </summary>
    public async Task<List<AnalyticsFindingDto>> Handle(ListAnalyticsFindingsQuery request, CancellationToken cancellationToken)
        => (await analytics.ListFindingsAsync(cancellationToken)).Select(AnalyticsMapper.ToFindingDto).ToList();

    /// <summary>
    /// Возвращает паспорт.
    /// </summary>
    public async Task<AnalyticsExtractionDto> Handle(GetAnalyticsExtractionQuery request, CancellationToken cancellationToken)
        => AnalyticsMapper.ToExtractionDto(await analytics.GetExtractionAsync(request.CheckId, cancellationToken));

    /// <summary>
    /// Возвращает паспорта.
    /// </summary>
    public async Task<List<AnalyticsExtractionDto>> Handle(ListAnalyticsExtractionsQuery request, CancellationToken cancellationToken)
        => (await analytics.ListExtractionsAsync(cancellationToken)).Select(AnalyticsMapper.ToExtractionDto).ToList();

    /// <summary>
    /// Возвращает решение.
    /// </summary>
    public async Task<AnalyticsDecisionDto> Handle(GetAnalyticsDecisionQuery request, CancellationToken cancellationToken)
        => AnalyticsMapper.ToDecisionDto(await analytics.GetDecisionAsync(request.DecisionId, cancellationToken));

    /// <summary>
    /// Возвращает решения.
    /// </summary>
    public async Task<List<AnalyticsDecisionDto>> Handle(ListAnalyticsDecisionsQuery request, CancellationToken cancellationToken)
        => (await analytics.ListDecisionsAsync(cancellationToken)).Select(AnalyticsMapper.ToDecisionDto).ToList();
}
