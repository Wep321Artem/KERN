namespace Domain.Exceptions;

/// <summary>
/// Сущность с таким уникальным значением уже существует.
/// </summary>
public class DuplicateEntityException : Exception
{
    /// <summary>
    /// Создаёт исключение с текстом о дубликате.
    /// </summary>
    public DuplicateEntityException(string message)
        : base(message)
    {
    }
}
