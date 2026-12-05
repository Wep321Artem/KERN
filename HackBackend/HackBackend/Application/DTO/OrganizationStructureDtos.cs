namespace Application.DTO;

/// <summary>
/// Краткие данные организационной структуры.
/// </summary>
public class OrganizationDto
{
    /// <summary>
    /// Идентификатор.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Название.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Пояснение.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Структура активна.
    /// </summary>
    public bool IsActive { get; set; }
}

/// <summary>
/// Создание организационной структуры.
/// </summary>
public class CreateOrganizationDto
{
    /// <summary>
    /// Название.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Пояснение.
    /// </summary>
    public string? Description { get; set; }
}

/// <summary>
/// Изменение организационной структуры.
/// </summary>
public class UpdateOrganizationDto
{
    /// <summary>
    /// Название.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Пояснение.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Структура активна.
    /// </summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Дерево одной организационной структуры.
/// </summary>
public class OrganizationTreeDto
{
    /// <summary>
    /// Идентификатор.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Название.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Пояснение.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Структура активна.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Корневые подразделения.
    /// </summary>
    public List<DepartmentNodeDto> Departments { get; set; } = [];
}

/// <summary>
/// Подразделение в дереве конструктора.
/// </summary>
public class DepartmentNodeDto
{
    /// <summary>
    /// Идентификатор.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Название.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Идентификатор вышестоящего подразделения.
    /// </summary>
    public int? ParentDepartmentId { get; set; }

    /// <summary>
    /// Порядок среди соседей.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Вложенные подразделения.
    /// </summary>
    public List<DepartmentNodeDto> Children { get; set; } = [];

    /// <summary>
    /// Должности подразделения.
    /// </summary>
    public List<PositionDto> Positions { get; set; } = [];
}

/// <summary>
/// Создание подразделения.
/// </summary>
public class CreateDepartmentDto
{
    /// <summary>
    /// Название.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Вышестоящее подразделение. Пусто для корня.
    /// </summary>
    public int? ParentDepartmentId { get; set; }

    /// <summary>
    /// Порядок среди соседей.
    /// </summary>
    public int SortOrder { get; set; }
}

/// <summary>
/// Перенос или переименование подразделения.
/// </summary>
public class UpdateDepartmentDto
{
    /// <summary>
    /// Название.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Новый родитель. Пусто, если подразделение становится корнем.
    /// </summary>
    public int? ParentDepartmentId { get; set; }

    /// <summary>
    /// Порядок среди соседей.
    /// </summary>
    public int SortOrder { get; set; }
}

/// <summary>
/// Должность и те, кто её сейчас занимает.
/// </summary>
public class PositionDto
{
    /// <summary>
    /// Идентификатор.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Название должности.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Подразделение.
    /// </summary>
    public int DepartmentId { get; set; }

    /// <summary>
    /// Вышестоящая должность.
    /// </summary>
    public int? ParentPositionId { get; set; }

    /// <summary>
    /// Порядок среди должностей подразделения.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Действующие назначения.
    /// </summary>
    public List<PositionAssignmentDto> Assignments { get; set; } = [];
}

/// <summary>
/// Создание должности.
/// </summary>
public class CreatePositionDto
{
    /// <summary>
    /// Название должности.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Вышестоящая должность. Пусто у верхней должности.
    /// </summary>
    public int? ParentPositionId { get; set; }

    /// <summary>
    /// Порядок среди должностей подразделения.
    /// </summary>
    public int SortOrder { get; set; }
}

/// <summary>
/// Перенос или переименование должности.
/// </summary>
public class UpdatePositionDto
{
    /// <summary>
    /// Название должности.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Подразделение.
    /// </summary>
    public int DepartmentId { get; set; }

    /// <summary>
    /// Вышестоящая должность.
    /// </summary>
    public int? ParentPositionId { get; set; }

    /// <summary>
    /// Порядок среди должностей подразделения.
    /// </summary>
    public int SortOrder { get; set; }
}

/// <summary>
/// Действующее назначение пользователя.
/// </summary>
public class PositionAssignmentDto
{
    /// <summary>
    /// Идентификатор назначения.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Пользователь.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Имя пользователя.
    /// </summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>
    /// Email пользователя.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Основное место.
    /// </summary>
    public bool IsPrimary { get; set; }

    /// <summary>
    /// Дата назначения в UTC.
    /// </summary>
    public DateTime AssignedAt { get; set; }
}

/// <summary>
/// Назначение пользователя на должность.
/// </summary>
public class AssignPositionDto
{
    /// <summary>
    /// Пользователь.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Сделать это место основным.
    /// </summary>
    public bool IsPrimary { get; set; }
}
