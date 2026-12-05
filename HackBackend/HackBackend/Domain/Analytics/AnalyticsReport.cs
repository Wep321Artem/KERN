namespace Domain.Analytics;

/// <summary>
/// Один акт для витрины: проект, редакция, прогон и строки отчёта.
/// </summary>
public class AnalyticsReport
{
    /// <summary>
    /// Проект акта.
    /// </summary>
    public DimProject Project { get; set; } = new();

    /// <summary>
    /// Редакция. Номер и проект проставляет запись.
    /// </summary>
    public DimVersion Version { get; set; } = new();

    /// <summary>
    /// Прогон проверки.
    /// </summary>
    public FactCheck Check { get; set; } = new();

    /// <summary>
    /// Паспорт прогона.
    /// </summary>
    public FactExtraction Extraction { get; set; } = new();

    /// <summary>
    /// Замечания.
    /// </summary>
    public List<FactFinding> Findings { get; set; } = [];

    /// <summary>
    /// Темы.
    /// </summary>
    public List<FactTopic> Topics { get; set; } = [];

    /// <summary>
    /// Пункты распорядительной части.
    /// </summary>
    public List<FactOperativeItem> OperativeItems { get; set; } = [];

    /// <summary>
    /// Суммы.
    /// </summary>
    public List<FactAmount> Amounts { get; set; } = [];

    /// <summary>
    /// Источники финансирования.
    /// </summary>
    public List<FactFundingSource> FundingSources { get; set; } = [];

    /// <summary>
    /// Адресаты.
    /// </summary>
    public List<FactAddressee> Addressees { get; set; } = [];
}
