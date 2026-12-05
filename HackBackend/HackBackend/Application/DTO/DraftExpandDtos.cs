namespace Application.DTO;

/// <summary>
/// Суть, из которой собирается проект документа.
/// </summary>
public class DraftExpandRequestDto
{
    /// <summary>
    /// Фраза пользователя. После trim не пустая и не длиннее 4000 символов.
    /// </summary>
    public string? Gist { get; set; }
}

/// <summary>
/// Готовый лист черновика. Сохранённый черновик эта ручка не меняет.
/// </summary>
public class DraftExpandDto
{
    /// <summary>
    /// Имя файла проекта.
    /// </summary>
    public string FileName { get; set; } = "Проект документа.docx";

    /// <summary>
    /// HTML листа: абзацы, без обёртки страницы.
    /// </summary>
    public string Html { get; set; } = string.Empty;
}
