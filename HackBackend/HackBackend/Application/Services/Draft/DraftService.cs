using Application.RepositoryAbstruct;
using Application.ServicesAbstractions;
using Domain.ModelsEntity;

namespace Application.Services.Drafts;

/// <summary>
/// Хранит один черновик на пользователя.
/// </summary>
public class DraftService(IDraftRepository repository, IUserActivityWriter activity) : IDraftService
{
    private const int MaxHtmlLength = 2_000_000;

    /// <summary>
    /// Возвращает черновик или сообщает, что его нет.
    /// </summary>
    public async Task<Draft> GetAsync(int userId, CancellationToken cancellationToken = default)
        => await repository.GetByUserAsync(userId, cancellationToken)
            ?? throw new KeyNotFoundException("Черновика нет.");

    /// <summary>
    /// Создаёт черновик или заменяет уже сохранённый.
    /// </summary>
    public async Task<Draft> SaveAsync(Draft draft, CancellationToken cancellationToken = default)
    {
        if (draft.UserId <= 0)
            throw new ArgumentException("Пользователь не указан.");
        if (string.IsNullOrEmpty(draft.FileName))
            throw new ArgumentException("Укажите имя файла.");
        if (draft.FileName.Length > 500)
            throw new ArgumentException("Имя файла длиннее 500 символов.");
        if (draft.Html.Length > MaxHtmlLength)
            throw new ArgumentException("Черновик слишком большой.");

        var existing = await repository.GetTrackedByUserAsync(draft.UserId, cancellationToken);
        if (existing is null)
        {
            draft.UpdatedAt = DateTime.UtcNow;
            await repository.AddAsync(draft, cancellationToken);
            await repository.SaveAsync(cancellationToken);
            await activity.RecordAsync(draft.UserId, draft.FileName, "create", cancellationToken);
            return draft;
        }

        existing.FileName = draft.FileName;
        existing.Html = draft.Html;
        existing.UpdatedAt = DateTime.UtcNow;
        await repository.SaveAsync(cancellationToken);
        await activity.RecordAsync(existing.UserId, existing.FileName, "edit", cancellationToken);
        return existing;
    }

    /// <summary>
    /// Удаляет черновик. Повторное удаление ничего не меняет.
    /// </summary>
    public async Task DeleteAsync(int userId, CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetTrackedByUserAsync(userId, cancellationToken);
        if (existing is null)
            return;

        var fileName = existing.FileName;
        repository.Remove(existing);
        await repository.SaveAsync(cancellationToken);
        await activity.RecordAsync(userId, fileName, "delete", cancellationToken);
    }
}
