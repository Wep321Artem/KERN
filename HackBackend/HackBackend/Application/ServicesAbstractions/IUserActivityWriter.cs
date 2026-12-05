namespace Application.ServicesAbstractions;

/// <summary>
/// Пишет действие пользователя в аналитику, не мешая сохранению самого документа.
/// </summary>
public interface IUserActivityWriter
{
    /// <summary>
    /// Запоминает создание, правку или удаление документа.
    /// </summary>
    Task RecordAsync(int userId, string fileName, string action, CancellationToken cancellationToken = default);
}
