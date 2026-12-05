namespace Domain.Exceptions;

/// <summary>
/// Email или пароль не подходят к активной учётной записи.
/// </summary>
public class InvalidCredentialsException : Exception
{
    /// <summary>
    /// Создаёт исключение с сообщением для клиента.
    /// </summary>
    public InvalidCredentialsException()
        : base("Неверный email или пароль.")
    {
    }
}
