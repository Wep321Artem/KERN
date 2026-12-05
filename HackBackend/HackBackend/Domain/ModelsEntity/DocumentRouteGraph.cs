namespace Domain.ModelsEntity;

/// <summary>
/// Схема маршрута документа: роли, узлы холста и передачи между ними.
/// </summary>
public class DocumentRouteGraph
{
    /// <summary>
    /// Роли, которые можно поставить на холст.
    /// </summary>
    public List<RouteRole> Roles { get; set; } = [];

    /// <summary>
    /// Узлы холста.
    /// </summary>
    public List<RouteNode> Nodes { get; set; } = [];

    /// <summary>
    /// Передачи между узлами.
    /// </summary>
    public List<RouteEdge> Edges { get; set; } = [];
}

/// <summary>
/// Роль в палитре схемы.
/// </summary>
public class RouteRole
{
    /// <summary>
    /// Идентификатор роли.
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Название роли.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Вид роли: lead, admin, unit или assist.
    /// </summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>
    /// Пояснение к роли.
    /// </summary>
    public string Note { get; set; } = string.Empty;
}

/// <summary>
/// Узел роли на холсте.
/// </summary>
public class RouteNode
{
    /// <summary>
    /// Идентификатор узла.
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Тип узла холста. Для маршрута это role.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Координаты на холсте.
    /// </summary>
    public RoutePoint Position { get; set; } = new();

    /// <summary>
    /// Данные роли внутри узла.
    /// </summary>
    public RouteNodeData Data { get; set; } = new();
}

/// <summary>
/// Координаты узла. Фронт рисует холст по этим числам.
/// </summary>
public class RoutePoint
{
    /// <summary>
    /// Смещение по горизонтали.
    /// </summary>
    public double X { get; set; }

    /// <summary>
    /// Смещение по вертикали.
    /// </summary>
    public double Y { get; set; }
}

/// <summary>
/// Данные узла роли.
/// </summary>
public class RouteNodeData
{
    /// <summary>
    /// Идентификатор роли из палитры.
    /// </summary>
    public string RoleId { get; set; } = string.Empty;

    /// <summary>
    /// Название на карточке узла.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Признак единственной начальной роли.
    /// </summary>
    public bool Start { get; set; }

    /// <summary>
    /// Вид роли: lead, admin, unit или assist.
    /// </summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>
    /// Пояснение на карточке узла.
    /// </summary>
    public string Note { get; set; } = string.Empty;
}

/// <summary>
/// Передача документа между двумя узлами.
/// </summary>
public class RouteEdge
{
    /// <summary>
    /// Идентификатор передачи.
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Узел, откуда уходит документ.
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Узел, куда приходит документ.
    /// </summary>
    public string Target { get; set; } = string.Empty;

    /// <summary>
    /// Тип стрелки холста. Для маршрута это route.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Вид передачи и подпись на стрелке.
    /// </summary>
    public RouteEdgeData Data { get; set; } = new();
}

/// <summary>
/// Вид передачи и короткая подпись.
/// </summary>
public class RouteEdgeData
{
    /// <summary>
    /// Вид передачи: pass, reject или return.
    /// </summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>
    /// Подпись на стрелке, не длиннее 48 символов.
    /// </summary>
    public string Condition { get; set; } = string.Empty;
}
