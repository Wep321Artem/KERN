namespace Domain.Exceptions;

/// <summary>
/// У пользователя нет права на это действие.
/// </summary>
public class AccessDeniedException : Exception
{
    /// <summary>
    /// Создаёт исключение с текстом для ответа 403.
    /// </summary>
    public AccessDeniedException(string message)
        : base(message)
    {
    }
}
