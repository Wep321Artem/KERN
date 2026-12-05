using Application.DTO;
using Application.RepositoryAbstruct;
using Application.ServicesAbstractions;

namespace Application.Services.Analytics;

/// <summary>
/// Собирает графики и строки таблиц из уже посчитанной аналитики.
/// </summary>
public class AnalyticsReportService(IAnalyticsRepository analytics, IUserRepository users) : IAnalyticsReportService
{
    private static readonly Dictionary<string, string> DecisionLabels = new(StringComparer.Ordinal)
    {
        ["provision"] = "Утвердить",
        ["assignment"] = "Поручить или выделить",
        ["measure_introduced"] = "Ввести",
        ["measure_cancelled"] = "Отменить",
    };

    private static readonly Dictionary<string, string> ActionLabels = new(StringComparer.Ordinal)
    {
        ["create"] = "Создание",
        ["edit"] = "Редактирование",
        ["delete"] = "Удаление",
    };

    /// <summary>
    /// Считает выпуск по месяцам и типам. В месяцы попадают только акты с датой в шапке.
    /// </summary>
    public async Task<AnalyticsActReportDto> ActsAsync(int? year, CancellationToken cancellationToken = default)
    {
        var selected = RequireYear(year);
        var rows = (await analytics.ListActReportAsync(selected, cancellationToken)).ToList();
        var dated = rows.Where(row => row.HasDate).ToList();
        return new AnalyticsActReportDto
        {
            Year = selected,
            Total = dated.Count,
            WithoutDate = rows.Count - dated.Count,
            ByMonth = dated
                .GroupBy(row => Month(row.CreatedAt))
                .OrderBy(group => group.Key)
                .Select(group => Point(group.Key, group.Key, group.Count()))
                .ToList(),
            ByType = dated
                .GroupBy(row => string.IsNullOrWhiteSpace(row.ActType) ? "Тип не указан" : row.ActType)
                .OrderByDescending(group => group.Count())
                .Select(group => Point(group.Key, group.Key, group.Count()))
                .ToList(),
            Rows = rows,
        };
    }

    /// <summary>
    /// Считает пункты решений по виду.
    /// </summary>
    public async Task<AnalyticsDecisionReportDto> DecisionsAsync(int? year, CancellationToken cancellationToken = default)
    {
        var selected = RequireYear(year);
        var rows = (await analytics.ListDecisionReportAsync(selected, cancellationToken)).ToList();
        foreach (var row in rows)
            row.Label = DecisionLabels.GetValueOrDefault(row.Kind, row.Kind);

        return new AnalyticsDecisionReportDto
        {
            Year = selected,
            Total = rows.Count,
            ByKind = rows
                .GroupBy(row => row.Kind)
                .OrderByDescending(group => group.Count())
                .Select(group => Point(group.Key, DecisionLabels.GetValueOrDefault(group.Key, group.Key), group.Count()))
                .ToList(),
            Rows = rows,
        };
    }

    /// <summary>
    /// Отдаёт названные суммы и число таких строк по месяцам.
    /// </summary>
    public async Task<AnalyticsAmountReportDto> AmountsAsync(int? year, CancellationToken cancellationToken = default)
    {
        var selected = RequireYear(year);
        var rows = (await analytics.ListAmountReportAsync(selected, cancellationToken)).ToList();
        return new AnalyticsAmountReportDto
        {
            Year = selected,
            Total = rows.Count,
            ByMonth = rows
                .GroupBy(row => Month(row.CreatedAt))
                .OrderBy(group => group.Key)
                .Select(group => Point(group.Key, group.Key, group.Count()))
                .ToList(),
            Rows = rows,
        };
    }

    /// <summary>
    /// Подставляет имена пользователей и считает действия.
    /// </summary>
    public async Task<AnalyticsActivityReportDto> ActivityAsync(int? year, CancellationToken cancellationToken = default)
    {
        var selected = RequireYear(year);
        var rows = (await analytics.ListActivityReportAsync(selected, cancellationToken)).ToList();
        var names = await users.GetNamesAsync(rows.Select(row => row.UserId).Distinct().ToArray(), cancellationToken);
        foreach (var row in rows)
        {
            row.UserName = names.GetValueOrDefault(row.UserId, $"Пользователь {row.UserId}");
            row.Label = ActionLabels.GetValueOrDefault(row.Action, row.Action);
        }

        return new AnalyticsActivityReportDto
        {
            Year = selected,
            Total = rows.Count,
            ByAction = ActionLabels
                .Select(pair => Point(pair.Key, pair.Value, rows.Count(row => row.Action == pair.Key)))
                .ToList(),
            ByUser = rows
                .GroupBy(row => row.UserId)
                .OrderByDescending(group => group.Count())
                .Select(group => Point(group.Key.ToString(), group.First().UserName, group.Count()))
                .ToList(),
            Rows = rows,
        };
    }

    private static int? RequireYear(int? year)
    {
        if (year is null)
            return null;
        if (year < 1990 || year > 2100)
            throw new ArgumentException("Год отчёта должен быть от 1990 до 2100.");
        return year;
    }

    private static string Month(DateTime value) => value.ToUniversalTime().ToString("yyyy-MM");

    private static AnalyticsReportPointDto Point(string key, string label, int count) => new()
    {
        Key = key,
        Label = label,
        Count = count,
    };
}
