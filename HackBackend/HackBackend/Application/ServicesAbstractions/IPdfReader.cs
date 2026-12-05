namespace Application.ServicesAbstractions;

/// <summary>
/// Читает число страниц и текст PDF.
/// </summary>
public interface IPdfReader
{
    /// <summary>
    /// Возвращает страницы и текст. Бросает ArgumentException, если файл не PDF.
    /// </summary>
    PdfReadResult Read(byte[] content);
}

/// <summary>
/// Текст и число страниц прочитанного PDF.
/// </summary>
public sealed class PdfReadResult
{
    /// <summary>
    /// Число страниц.
    /// </summary>
    public int PageCount { get; init; }

    /// <summary>
    /// Текст первой страницы.
    /// </summary>
    public string FirstPageText { get; init; } = string.Empty;

    /// <summary>
    /// Текст нескольких первых страниц для поиска ссылок.
    /// </summary>
    public string Text { get; init; } = string.Empty;
}
