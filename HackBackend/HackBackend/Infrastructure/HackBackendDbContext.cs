using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

/// <summary>
/// Контекст базы данных приложения.
/// </summary>
public class HackBackendDbContext(DbContextOptions<HackBackendDbContext> options) : DbContext(options)
{
    /// <summary>
    /// Пользователи.
    /// </summary>
    public DbSet<User> Users => Set<User>();

    /// <summary>
    /// Роли.
    /// </summary>
    public DbSet<Role> Roles => Set<Role>();

    /// <summary>
    /// Права доступа.
    /// </summary>
    public DbSet<Permission> Permissions => Set<Permission>();

    /// <summary>
    /// Связи ролей и прав.
    /// </summary>
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    /// <summary>
    /// Организационные структуры.
    /// </summary>
    public DbSet<Organization> Organizations => Set<Organization>();

    /// <summary>
    /// Подразделения.
    /// </summary>
    public DbSet<Department> Departments => Set<Department>();

    /// <summary>
    /// Должности.
    /// </summary>
    public DbSet<Position> Positions => Set<Position>();

    /// <summary>
    /// Назначения пользователей на должности.
    /// </summary>
    public DbSet<PositionAssignment> PositionAssignments => Set<PositionAssignment>();

    /// <summary>
    /// Карточки документов для поиска по маркерам.
    /// </summary>
    public DbSet<DocumentMarker> DocumentMarkers => Set<DocumentMarker>();

    /// <summary>
    /// Файлы PDF карточек.
    /// </summary>
    public DbSet<DocumentFile> DocumentFiles => Set<DocumentFile>();

    /// <summary>
    /// Проверки комплектов.
    /// </summary>
    public DbSet<DocumentCheck> DocumentChecks => Set<DocumentCheck>();

    /// <summary>
    /// Замечания проверок.
    /// </summary>
    public DbSet<DocumentCheckFinding> DocumentCheckFindings => Set<DocumentCheckFinding>();

    /// <summary>
    /// Черновики пользователей.
    /// </summary>
    public DbSet<Draft> Drafts => Set<Draft>();

    /// <summary>
    /// Схема маршрута учреждения.
    /// </summary>
    public DbSet<DocumentRoute> DocumentRoutes => Set<DocumentRoute>();

    /// <summary>
    /// Подключает конфигурации сущностей из сборки Infrastructure.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(HackBackendDbContext).Assembly,
            type => type.Namespace?.StartsWith("Infrastructure.Analytics") != true);
        base.OnModelCreating(modelBuilder);
    }
}
