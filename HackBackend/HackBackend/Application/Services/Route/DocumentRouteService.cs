using Application.AuthAbstractions;
using Application.RepositoryAbstruct;
using Application.ServicesAbstractions;
using Domain.Enum;
using Domain.Exceptions;
using Domain.ModelsEntity;

namespace Application.Services.Routes;

/// <summary>
/// Проверяет схему маршрута и хранит одну схему на учреждение.
/// </summary>
public class DocumentRouteService(IDocumentRouteRepository repository, IPermissionService permissions) : IDocumentRouteService
{
    private static readonly HashSet<string> RoleKinds = new(StringComparer.Ordinal) { "lead", "admin", "unit", "assist" };
    private static readonly HashSet<string> EdgeKinds = new(StringComparer.Ordinal) { "pass", "reject", "return" };

    /// <summary>
    /// Возвращает схему. Без права администратора доступ закрыт.
    /// </summary>
    public async Task<DocumentRouteGraph> GetAsync(int userId, CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(userId, cancellationToken);
        return await repository.GetAsync(cancellationToken)
            ?? throw new KeyNotFoundException("Схема ещё не сохранена.");
    }

    /// <summary>
    /// Проверяет граф и сохраняет его. Без права администратора доступ закрыт.
    /// </summary>
    public async Task<DocumentRouteGraph> SaveAsync(int userId, DocumentRouteGraph graph, CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(userId, cancellationToken);
        Validate(graph);
        await repository.SaveAsync(graph, cancellationToken);
        return graph;
    }

    private async Task RequireAdminAsync(int userId, CancellationToken cancellationToken)
    {
        var owned = await permissions.GetPermissionsAsync(userId, cancellationToken);
        if (!owned.Contains(PermissionName.Admin))
            throw new AccessDeniedException("Недостаточно прав.");
    }

    private static void Validate(DocumentRouteGraph graph)
    {
        if (graph.Roles.Count > 100 || graph.Nodes.Count > 300 || graph.Edges.Count > 600)
            throw new ArgumentException("Схема слишком большая.");

        var roleIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var role in graph.Roles)
        {
            RequireText(role.Id, 100, "Укажите идентификатор роли.", "Идентификатор роли длиннее 100 символов.");
            RequireText(role.Name, 200, "Укажите название роли.", "Название роли длиннее 200 символов.");
            RequireKind(role.Kind, RoleKinds, "Неизвестный вид роли.");
            role.Note = Limit(role.Note, 200, "Пояснение роли длиннее 200 символов.");
            if (!roleIds.Add(role.Id))
                throw new ArgumentException("Роль с таким идентификатором уже есть.");
        }

        var nodeIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in graph.Nodes)
        {
            RequireText(node.Id, 100, "Укажите идентификатор узла.", "Идентификатор узла длиннее 100 символов.");
            if (node.Type != "role")
                throw new ArgumentException("Неизвестный тип узла.");
            if (node.Position is null || !double.IsFinite(node.Position.X) || !double.IsFinite(node.Position.Y))
                throw new ArgumentException("Укажите координаты узла.");
            if (node.Data is null)
                throw new ArgumentException("Укажите данные узла.");

            RequireText(node.Data.Name, 200, "Укажите название узла.", "Название узла длиннее 200 символов.");
            RequireKind(node.Data.Kind, RoleKinds, "Неизвестный вид роли.");
            node.Data.Note = Limit(node.Data.Note, 200, "Пояснение узла длиннее 200 символов.");
            if (string.IsNullOrEmpty(node.Data.RoleId) || !roleIds.Contains(node.Data.RoleId))
                throw new ArgumentException("Узел ссылается на роль, которой нет в списке.");
            if (!nodeIds.Add(node.Id))
                throw new ArgumentException("Узел с таким идентификатором уже есть.");
        }

        var starts = graph.Nodes.Count(node => node.Data.Start);
        if (starts != 1)
            throw new ArgumentException("Нужна ровно одна начальная роль.");

        var pairs = new HashSet<string>(StringComparer.Ordinal);
        var edgeIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var edge in graph.Edges)
        {
            RequireText(edge.Id, 100, "Укажите идентификатор передачи.", "Идентификатор передачи длиннее 100 символов.");
            if (!edgeIds.Add(edge.Id))
                throw new ArgumentException("Передача с таким идентификатором уже есть.");
            if (edge.Type != "route")
                throw new ArgumentException("Неизвестный тип передачи.");
            if (!nodeIds.Contains(edge.Source) || !nodeIds.Contains(edge.Target))
                throw new ArgumentException("Передача ссылается на роль, которой нет на схеме.");
            if (edge.Source == edge.Target)
                throw new ArgumentException("Роль не может передавать документ самой себе.");
            if (!pairs.Add($"{edge.Source}\n{edge.Target}"))
                throw new ArgumentException("Между этими ролями уже есть передача.");
            if (edge.Data is null)
                throw new ArgumentException("Укажите вид передачи.");

            RequireKind(edge.Data.Kind, EdgeKinds, "Неизвестный вид передачи.");
            edge.Data.Condition = Limit(edge.Data.Condition, 48, "Подпись на стрелке длиннее 48 символов.");
            if ((edge.Data.Kind is "reject" or "return") && edge.Data.Condition.Length == 0)
                throw new ArgumentException("Для замечания и возврата нужна подпись.");
        }
    }

    private static void RequireText(string value, int maxLength, string missingMessage, string tooLongMessage)
    {
        if (string.IsNullOrEmpty(value))
            throw new ArgumentException(missingMessage);
        if (value.Length > maxLength)
            throw new ArgumentException(tooLongMessage);
    }

    private static void RequireKind(string value, HashSet<string> allowed, string message)
    {
        if (!allowed.Contains(value))
            throw new ArgumentException(message);
    }

    private static string Limit(string value, int maxLength, string tooLongMessage)
    {
        if (value.Length > maxLength)
            throw new ArgumentException(tooLongMessage);
        return value;
    }
}
