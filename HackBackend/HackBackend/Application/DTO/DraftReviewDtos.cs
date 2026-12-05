namespace Application.DTO;

/// <summary>
/// Текст черновика, который нужно оценить.
/// </summary>
public class DraftReviewRequestDto
{
    /// <summary>
    /// Имя файла. Можно пустое, длиннее 500 символов обрезается.
    /// </summary>
    public string? FileName { get; set; }

    /// <summary>
    /// HTML страниц. Можно пустой.
    /// </summary>
    public string? Html { get; set; }
}

/// <summary>
/// Балл, вердикт, паспорт и замечания.
/// </summary>
public class DraftReviewDto
{
    /// <summary>
    /// Балл от 0 до 100.
    /// </summary>
    public int Score { get; set; }

    /// <summary>
    /// ready или needs_work.
    /// </summary>
    public string Verdict { get; set; } = string.Empty;

    /// <summary>
    /// Цифровой паспорт.
    /// </summary>
    public DraftPassportDto Passport { get; set; } = new();

    /// <summary>
    /// Замечания, не больше 40.
    /// </summary>
    public List<DraftIssueDto> Issues { get; set; } = [];
}

/// <summary>
/// Поля паспорта. Все строки.
/// </summary>
public class DraftPassportDto
{
    /// <summary>
    /// Тип документа.
    /// </summary>
    public string Type { get; set; } = "Не определён";

    /// <summary>
    /// Первая найденная сумма.
    /// </summary>
    public string Budget { get; set; } = "Не найден";

    /// <summary>
    /// До двух дат.
    /// </summary>
    public string Dates { get; set; } = "Не найдены";

    /// <summary>
    /// Срок действия.
    /// </summary>
    public string Validity { get; set; } = "Не указан";

    /// <summary>
    /// Короткая суть.
    /// </summary>
    public string Summary { get; set; } = "Не указан";
}

/// <summary>
/// Одно замечание к черновику.
/// </summary>
public class DraftIssueDto
{
    /// <summary>
    /// Уникальный код внутри ответа.
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// critical, spelling, space или reference.
    /// </summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>
    /// Фрагмент из текста.
    /// </summary>
    public string Quote { get; set; } = string.Empty;

    /// <summary>
    /// Замена. null, если править автоматически нельзя.
    /// </summary>
    public string? Suggestion { get; set; }

    /// <summary>
    /// Одна фраза для человека.
    /// </summary>
    public string Note { get; set; } = string.Empty;
}
