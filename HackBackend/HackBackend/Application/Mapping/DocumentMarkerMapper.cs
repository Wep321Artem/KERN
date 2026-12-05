using Application.DTO;
using Domain.ModelsEntity;

namespace Application.Mapping;

/// <summary>
/// Перевод карточки документа между моделью и DTO.
/// </summary>
public static class DocumentMarkerMapper
{
    /// <summary>
    /// Собирает модель из входных данных. Пустые строки становятся пустым значением.
    /// </summary>
    public static DocumentMarker ToModel(CreateDocumentMarkerDto request) => new()
    {
        FileName = Clean(request.FileName) ?? string.Empty,
        PdfPageCount = request.PdfPageCount,
        ReadingMethod = Clean(request.ReadingMethod),
        FileForm = Clean(request.FileForm),
        ActLevel = Clean(request.ActLevel),
        HeaderAuthority = Clean(request.HeaderAuthority),
        ActType = Clean(request.ActType),
        FirstPageSignature = Clean(request.FirstPageSignature),
        InstructionFragment = Clean(request.InstructionFragment),
        CompilerFragment = Clean(request.CompilerFragment),
        DepartmentHeadMention = Clean(request.DepartmentHeadMention),
        IdenticalFileHash = Clean(request.IdenticalFileHash),
        OpeningLines = Clean(request.OpeningLines),
        HeaderCheckNote = Clean(request.HeaderCheckNote)
    };

    /// <summary>
    /// Собирает DTO из сохранённой модели.
    /// </summary>
    public static DocumentMarkerDto ToDto(DocumentMarker marker) => new()
    {
        Id = marker.Id,
        FileName = marker.FileName,
        PdfPageCount = marker.PdfPageCount,
        ReadingMethod = marker.ReadingMethod,
        FileForm = marker.FileForm,
        ActLevel = marker.ActLevel,
        HeaderAuthority = marker.HeaderAuthority,
        ActType = marker.ActType,
        FirstPageSignature = marker.FirstPageSignature,
        InstructionFragment = marker.InstructionFragment,
        CompilerFragment = marker.CompilerFragment,
        DepartmentHeadMention = marker.DepartmentHeadMention,
        IdenticalFileHash = marker.IdenticalFileHash,
        OpeningLines = marker.OpeningLines,
        HeaderCheckNote = marker.HeaderCheckNote,
        CreatedAt = marker.CreatedAt,
        Status = marker.Status
    };

    /// <summary>
    /// Собирает строку списка из карточки.
    /// </summary>
    public static DocumentListItemDto ToListItem(DocumentMarker marker) => new()
    {
        Id = marker.Id,
        FileName = marker.FileName,
        PdfPageCount = marker.PdfPageCount,
        ReadingMethod = marker.ReadingMethod,
        CreatedAt = marker.CreatedAt,
        Status = marker.Status
    };

    private static string? Clean(string? value)
    {
        var text = value?.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }
}
