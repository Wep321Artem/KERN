using Application.RepositoryAbstruct;
using Application.ServicesAbstractions;
using Domain.Analytics;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Analytics;

/// <summary>
/// Пишет действие в fact_user_activity. Сбой аналитики не отменяет уже сохранённый документ.
/// </summary>
public class UserActivityWriter(IAnalyticsRepository repository, ILogger<UserActivityWriter> logger) : IUserActivityWriter
{
    /// <summary>
    /// Запоминает создание, правку или удаление.
    /// </summary>
    public async Task RecordAsync(int userId, string fileName, string action, CancellationToken cancellationToken = default)
    {
        var name = Path.GetFileName(fileName ?? string.Empty).Trim();
        if (userId <= 0 || name.Length == 0 || name.Length > 500 || !AnalyticsValues.UserActions.Contains(action))
        {
            logger.LogWarning("Действие пользователя не записано: пользователь {UserId}, документ {FileName}, тип {Action}.", userId, name, action);
            return;
        }

        try
        {
            await repository.AddUserActivityAsync(new FactUserActivity
            {
                UserId = userId,
                FileName = name,
                Action = action,
                OccurredAt = DateTime.UtcNow,
            }, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Не удалось записать действие {Action} пользователя {UserId} с документом {FileName}.", action, userId, name);
        }
    }
}