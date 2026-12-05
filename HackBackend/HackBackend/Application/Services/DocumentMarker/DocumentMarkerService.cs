using Application.RepositoryAbstruct;
using Application.ServicesAbstractions;
using Domain.ModelsEntity;

namespace Application.Services.Documents;

/// <summary>
/// Проверяет маркеры, сохраняет карточки и после загрузки PDF проверяет комплект.
/// </summary>
public class DocumentMarkerService(
    IDocumentMarkerRepository repository,
    IPdfReader pdfReader,
    IUserActivityWriter activity) : IDocumentMarkerService
{
    private const int MaxPdfBytes = 20 * 1024 * 1024;

    /// <summary>
    /// Проверяет и сохраняет одну карточку без файла и без проверки комплекта.
    /// </summary>
    public async Task<DocumentMarker> AddAsync(DocumentMarker marker, CancellationToken cancellationToken = default)
    {
        PrepareCard(marker);
        Validate(marker, null);
        await repository.AddAsync(marker, cancellationToken);
        await repository.SaveAsync(cancellationToken);
        await activity.RecordAsync(marker.UserId, marker.FileName, "create", cancellationToken);
        return marker;
    }

    /// <summary>
    /// Проверяет и сохраняет набор карточек одной транзакцией контекста.
    /// </summary>
    public async Task<IReadOnlyList<DocumentMarker>> AddRangeAsync(IReadOnlyList<DocumentMarker> markers, CancellationToken cancellationToken = default)
    {
        if (markers.Count == 0)
            throw new ArgumentException("Список документов пуст.");

        for (var index = 0; index < markers.Count; index++)
        {
            PrepareCard(markers[index]);
            Validate(markers[index], index + 1);
        }

        await repository.AddRangeAsync(markers, cancellationToken);
        await repository.SaveAsync(cancellationToken);
        return markers;
    }

    /// <summary>
    /// Сохраняет PDF, считает страницы и пересчитывает проверки файлов этого пользователя.
    /// </summary>
    public async Task<DocumentMarker> AddFileAsync(int userId, string fileName, byte[] content, CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
            throw new ArgumentException("Пользователь не указан.");

        var name = Path.GetFileName(fileName ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name) || !name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Нужен файл PDF.");
        if (name.Length > 500)
            throw new ArgumentException("Имя файла длиннее 500 символов.");
        if (content is null || content.Length == 0)
            throw new ArgumentException("Файл не передан.");
        if (content.Length > MaxPdfBytes)
            throw new ArgumentException("Файл больше 20 МБ.");

        var read = pdfReader.Read(content);
        var marker = new DocumentMarker
        {
            UserId = userId,
            FileName = name,
            PdfPageCount = read.PageCount,
            ReadingMethod = "upload",
            CreatedAt = DateTime.UtcNow,
            Status = DocumentStatuses.Review,
            File = new DocumentFile { Content = content }
        };
        if (string.IsNullOrWhiteSpace(read.FirstPageText))
            marker.HeaderCheckNote = "Нет текстового слоя, шапку нужно сверить.";

        var owned = await repository.ListTrackedWithFilesAsync(userId, cancellationToken);
        var names = owned.Select(item => item.FileName).Append(name).ToList();
        ApplyCheck(marker, DocumentPackageInspector.Inspect(name, read.FirstPageText, read.Text, names.Where(item => !SameFile(item, name)).ToList()));

        foreach (var other in owned)
        {
            if (other.File is null)
                continue;

            PdfReadResult otherRead;
            try
            {
                otherRead = pdfReader.Read(other.File.Content);
            }
            catch (ArgumentException)
            {
                otherRead = new PdfReadResult();
            }

            var otherNames = names.Where(item => !SameFile(item, other.FileName)).ToList();
            ApplyCheck(other, DocumentPackageInspector.Inspect(other.FileName, otherRead.FirstPageText, otherRead.Text, otherNames));
            other.HeaderCheckNote = string.IsNullOrWhiteSpace(otherRead.FirstPageText)
                ? "Нет текстового слоя, шапку нужно сверить."
                : null;
        }

        await repository.AddAsync(marker, cancellationToken);
        await repository.SaveAsync(cancellationToken);
        await activity.RecordAsync(userId, name, "create", cancellationToken);
        return marker;
    }

    /// <summary>
    /// Возвращает карточку владельца или сообщает, что её нет.
    /// </summary>
    public async Task<DocumentMarker> GetAsync(int id, int userId, CancellationToken cancellationToken = default)
        => await repository.GetAsync(id, userId, cancellationToken)
            ?? throw new KeyNotFoundException("Карточка документа не найдена.");

    /// <summary>
    /// Возвращает карточки владельца.
    /// </summary>
    public Task<IReadOnlyList<DocumentMarker>> ListAsync(int userId, CancellationToken cancellationToken = default)
        => repository.ListAsync(userId, cancellationToken);

    /// <summary>
    /// Возвращает PDF владельца.
    /// </summary>
    public async Task<DocumentMarker> GetWithFileAsync(int documentId, int userId, CancellationToken cancellationToken = default)
    {
        var file = await repository.GetFileAsync(documentId, userId, cancellationToken);
        if (file?.Document is null)
            throw new KeyNotFoundException("Файл не найден.");

        file.Document.File = file;
        return file.Document;
    }

    /// <summary>
    /// Возвращает проверку. Чужая карточка и отсутствие проверки — разные ответы.
    /// </summary>
    public async Task<DocumentCheck> GetCheckAsync(int documentId, int userId, CancellationToken cancellationToken = default)
    {
        _ = await GetAsync(documentId, userId, cancellationToken);
        return await repository.GetCheckAsync(documentId, userId, cancellationToken)
            ?? throw new KeyNotFoundException("Проверки пока нет.");
    }

    /// <summary>
    /// Возвращает проверки владельца.
    /// </summary>
    public Task<IReadOnlyList<DocumentCheck>> ListChecksAsync(int userId, CancellationToken cancellationToken = default)
        => repository.ListChecksAsync(userId, cancellationToken);

    private static void ApplyCheck(DocumentMarker marker, PackageCheck result)
    {
        var check = marker.Check ?? new DocumentCheck();
        check.Summary = result.Summary;
        check.CreatedAt = DateTime.UtcNow;
        check.Findings.Clear();
        foreach (var finding in result.Findings)
            check.Findings.Add(finding);

        marker.Check = check;
        marker.Status = result.Findings.Count == 0 ? DocumentStatuses.Checked : DocumentStatuses.Review;
    }

    private static void PrepareCard(DocumentMarker marker)
    {
        if (marker.UserId <= 0)
            throw new ArgumentException("Пользователь не указан.");

        marker.CreatedAt = DateTime.UtcNow;
        marker.Status = DocumentStatuses.Review;
    }

    private static bool SameFile(string left, string right)
        => string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);

    private static void Validate(DocumentMarker marker, int? position)
    {
        var prefix = position is null ? string.Empty : $"Документ {position}: ";
        marker.FileName = Require(marker.FileName, 500, $"{prefix}укажите имя файла.", $"{prefix}имя файла длиннее 500 символов.");
        if (marker.PdfPageCount < 0)
            throw new ArgumentException($"{prefix}число страниц не может быть отрицательным.");

        marker.ReadingMethod = Optional(marker.ReadingMethod, 200, $"{prefix}способ чтения длиннее 200 символов.");
        marker.FileForm = Optional(marker.FileForm, 200, $"{prefix}форма файла длиннее 200 символов.");
        marker.ActLevel = Optional(marker.ActLevel, 200, $"{prefix}уровень акта длиннее 200 символов.");
        marker.HeaderAuthority = Optional(marker.HeaderAuthority, 500, $"{prefix}орган в шапке длиннее 500 символов.");
        marker.ActType = Optional(marker.ActType, 200, $"{prefix}вид акта длиннее 200 символов.");
        marker.IdenticalFileHash = Optional(marker.IdenticalFileHash, 128, $"{prefix}отметка идентичного файла длиннее 128 символов.");
        marker.HeaderCheckNote = Optional(marker.HeaderCheckNote, 200, $"{prefix}отметка сверки шапки длиннее 200 символов.");
    }

    private static string Require(string? value, int maxLength, string missingMessage, string tooLongMessage)
    {
        if (string.IsNullOrEmpty(value))
            throw new ArgumentException(missingMessage);
        if (value.Length > maxLength)
            throw new ArgumentException(tooLongMessage);
        return value;
    }

    private static string? Optional(string? value, int maxLength, string tooLongMessage)
    {
        if (string.IsNullOrEmpty(value))
            return null;
        if (value.Length > maxLength)
            throw new ArgumentException(tooLongMessage);
        return value;
    }
}
