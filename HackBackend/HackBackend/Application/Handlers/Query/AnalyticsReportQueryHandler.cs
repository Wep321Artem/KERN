using Application.DTO;
using Application.QueryModels.Analytics;
using Application.ServicesAbstractions;
using MediatR;

namespace Application.Handlers.Query;

/// <summary>
/// Отдаёт готовые отчёты для графиков и таблиц.
/// </summary>
public class AnalyticsReportQueryHandler(IAnalyticsReportService reports) :
    IRequestHandler<GetActReportQuery, AnalyticsActReportDto>,
    IRequestHandler<GetDecisionReportQuery, AnalyticsDecisionReportDto>,
    IRequestHandler<GetAmountReportQuery, AnalyticsAmountReportDto>,
    IRequestHandler<GetActivityReportQuery, AnalyticsActivityReportDto>
{
    /// <summary>
    /// Возвращает выпуск актов.
    /// </summary>
    public Task<AnalyticsActReportDto> Handle(GetActReportQuery request, CancellationToken cancellationToken)
        => reports.ActsAsync(request.Year, cancellationToken);

    /// <summary>
    /// Возвращает решения.
    /// </summary>
    public Task<AnalyticsDecisionReportDto> Handle(GetDecisionReportQuery request, CancellationToken cancellationToken)
        => reports.DecisionsAsync(request.Year, cancellationToken);

    /// <summary>
    /// Возвращает суммы.
    /// </summary>
    public Task<AnalyticsAmountReportDto> Handle(GetAmountReportQuery request, CancellationToken cancellationToken)
        => reports.AmountsAsync(request.Year, cancellationToken);

    /// <summary>
    /// Возвращает действия пользователей.
    /// </summary>
    public Task<AnalyticsActivityReportDto> Handle(GetActivityReportQuery request, CancellationToken cancellationToken)
        => reports.ActivityAsync(request.Year, cancellationToken);
}
