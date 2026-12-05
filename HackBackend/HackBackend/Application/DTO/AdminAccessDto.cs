namespace Application.DTO;

/// <summary>
/// Ответ о доступе к разделу администратора.
/// </summary>
public class AdminAccessDto
{
    /// <summary>
    /// Признак открытого раздела.
    /// </summary>
    public string Access { get; set; } = "admin";
}
