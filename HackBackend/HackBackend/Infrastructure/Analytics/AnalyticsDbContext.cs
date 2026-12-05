using Domain.Analytics;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Analytics;

/// <summary>
/// Контекст аналитической базы. Рабочие карточки и файлы здесь не хранятся.
/// </summary>
public class AnalyticsDbContext(DbContextOptions<AnalyticsDbContext> options) : DbContext(options)
{
    /// <summary>
    /// Имя строки подключения.
    /// </summary>
    public const string ConnectionStringName = "HackBackendAnalytics";

    /// <summary>
    /// Проекты.
    /// </summary>
    public DbSet<DimProject> Projects => Set<DimProject>();

    /// <summary>
    /// Редакции.
    /// </summary>
    public DbSet<DimVersion> Versions => Set<DimVersion>();

    /// <summary>
    /// Прогоны проверки.
    /// </summary>
    public DbSet<FactCheck> Checks => Set<FactCheck>();

    /// <summary>
    /// Замечания.
    /// </summary>
    public DbSet<FactFinding> Findings => Set<FactFinding>();

    /// <summary>
    /// Паспорта проверок.
    /// </summary>
    public DbSet<FactExtraction> Extractions => Set<FactExtraction>();

    /// <summary>
    /// Решения согласующих.
    /// </summary>
    public DbSet<FactDecision> Decisions => Set<FactDecision>();

    /// <summary>
    /// Тематические метки.
    /// </summary>
    public DbSet<FactTopic> Topics => Set<FactTopic>();

    /// <summary>
    /// Решения распорядительной части.
    /// </summary>
    public DbSet<FactOperativeItem> OperativeItems => Set<FactOperativeItem>();

    /// <summary>
    /// Денежные суммы.
    /// </summary>
    public DbSet<FactAmount> Amounts => Set<FactAmount>();

    /// <summary>
    /// Источники софинансирования.
    /// </summary>
    public DbSet<FactFundingSource> FundingSources => Set<FactFundingSource>();

    /// <summary>
    /// Адресаты.
    /// </summary>
    public DbSet<FactAddressee> Addressees => Set<FactAddressee>();

    /// <summary>
    /// Действия пользователей с документами.
    /// </summary>
    public DbSet<FactUserActivity> UserActivities => Set<FactUserActivity>();

    /// <summary>
    /// Подключает только конфигурации аналитики из этой сборки.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AnalyticsDbContext).Assembly,
            type => type.Namespace?.StartsWith("Infrastructure.Analytics") == true);
        base.OnModelCreating(modelBuilder);
    }
}
