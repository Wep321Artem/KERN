using Application.DTO;
using MediatR;

namespace Application.QueryModels.Analytics;

/// <summary>
/// Отчёт о выпуске актов.
/// </summary>
public class GetActReportQuery : IRequest<AnalyticsActReportDto>
{
    /// <summary>
    /// Год. Пусто — все годы.
    /// </summary>
    public int? Year { get; set; }
}

/// <summary>
/// Отчёт о решениях.
/// </summary>
public class GetDecisionReportQuery : IRequest<AnalyticsDecisionReportDto>
{
    /// <summary>
    /// Год. Пусто — все годы.
    /// </summary>
    public int? Year { get; set; }
}

/// <summary>
/// Отчёт о суммах.
/// </summary>
public class GetAmountReportQuery : IRequest<AnalyticsAmountReportDto>
{
    /// <summary>
    /// Год. Пусто — все годы.
    /// </summary>
    public int? Year { get; set; }
}

/// <summary>
/// Отчёт о действиях пользователей.
/// </summary>
public class GetActivityReportQuery : IRequest<AnalyticsActivityReportDto>
{
    /// <summary>
    /// Год. Пусто — все годы.
    /// </summary>
    public int? Year { get; set; }
}
