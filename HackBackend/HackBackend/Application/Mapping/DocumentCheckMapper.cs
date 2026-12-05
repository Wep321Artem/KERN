using Application.DTO;
using Domain.ModelsEntity;

namespace Application.Mapping;

/// <summary>
/// Перевод проверки комплекта в DTO.
/// </summary>
public static class DocumentCheckMapper
{
    /// <summary>
    /// Собирает проверку одного документа.
    /// </summary>
    public static DocumentCheckDto ToDto(DocumentCheck check) => new()
    {
        DocumentId = check.DocumentId,
        Status = check.Document.Status,
        Summary = check.Summary,
        Findings = check.Findings
            .OrderBy(finding => finding.Id)
            .Select(finding => new DocumentCheckFindingDto
            {
                Id = finding.Id,
                Kind = finding.Kind,
                Message = finding.Message
            })
            .ToList()
    };

    /// <summary>
    /// Собирает строку списка проверок.
    /// </summary>
    public static DocumentCheckListItemDto ToListItem(DocumentCheck check) => new()
    {
        DocumentId = check.DocumentId,
        FileName = check.Document.FileName,
        Status = check.Document.Status,
        Summary = check.Summary,
        CreatedAt = check.CreatedAt
    };
}
