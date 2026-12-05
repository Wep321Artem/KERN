using Application.DTO;

namespace Application.ServicesAbstractions;

/// <summary>
/// Готовые выборки для графиков и таблиц годового отчёта.
/// </summary>
public interface IAnalyticsReportService
{
    /// <summary>
    /// Сколько актов вышло.
    /// </summary>
    Task<AnalyticsActReportDto> ActsAsync(int? year, CancellationToken cancellationToken = default);

    /// <summary>
    /// Какие решения приняты.
    /// </summary>
    Task<AnalyticsDecisionReportDto> DecisionsAsync(int? year, CancellationToken cancellationToken = default);

    /// <summary>
    /// Какие суммы названы.
    /// </summary>
    Task<AnalyticsAmountReportDto> AmountsAsync(int? year, CancellationToken cancellationToken = default);

    /// <summary>
    /// Что сделали пользователи.
    /// </summary>
    Task<AnalyticsActivityReportDto> ActivityAsync(int? year, CancellationToken cancellationToken = default);
}
