namespace Application.DTO;

/// <summary>
/// Схема маршрута документа.
/// </summary>
public class DocumentRouteDto
{
    /// <summary>
    /// Роли палитры.
    /// </summary>
    public List<RouteRoleDto> Roles { get; set; } = [];

    /// <summary>
    /// Узлы холста.
    /// </summary>
    public List<RouteNodeDto> Nodes { get; set; } = [];

    /// <summary>
    /// Передачи между узлами.
    /// </summary>
    public List<RouteEdgeDto> Edges { get; set; } = [];
}

/// <summary>
/// Роль в палитре схемы.
/// </summary>
public class RouteRoleDto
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
public class RouteNodeDto
{
    /// <summary>
    /// Идентификатор узла.
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Тип узла. Для маршрута это role.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Координаты на холсте.
    /// </summary>
    public RoutePointDto Position { get; set; } = new();

    /// <summary>
    /// Данные роли внутри узла.
    /// </summary>
    public RouteNodeDataDto Data { get; set; } = new();
}

/// <summary>
/// Координаты узла.
/// </summary>
public class RoutePointDto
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
public class RouteNodeDataDto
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
    /// Признак начальной роли. На схеме такая роль ровно одна.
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
/// Передача документа между узлами.
/// </summary>
public class RouteEdgeDto
{
    /// <summary>
    /// Идентификатор передачи.
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Узел-источник.
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Узел-получатель.
    /// </summary>
    public string Target { get; set; } = string.Empty;

    /// <summary>
    /// Тип стрелки. Для маршрута это route.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Вид передачи и подпись.
    /// </summary>
    public RouteEdgeDataDto Data { get; set; } = new();
}

/// <summary>
/// Вид передачи и подпись на стрелке.
/// </summary>
public class RouteEdgeDataDto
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
