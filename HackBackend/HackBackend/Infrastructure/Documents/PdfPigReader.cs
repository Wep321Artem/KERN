using System.Text;
using Application.ServicesAbstractions;
using UglyToad.PdfPig;

namespace Infrastructure.Documents;

/// <summary>
/// Читает PDF через PdfPig.
/// </summary>
public class PdfPigReader : IPdfReader
{
    /// <summary>
    /// Возвращает число страниц и текст первых страниц.
    /// </summary>
    public PdfReadResult Read(byte[] content)
    {
        if (!LooksLikePdf(content))
            throw new ArgumentException("Нужен файл PDF.");

        try
        {
            using var document = PdfDocument.Open(content);
            if (document.NumberOfPages <= 0)
                throw new ArgumentException("PDF не содержит страниц.");

            var first = document.GetPage(1).Text ?? string.Empty;
            var text = new StringBuilder();
            var last = Math.Min(document.NumberOfPages, 8);
            for (var number = 1; number <= last; number++)
            {
                text.AppendLine(document.GetPage(number).Text);
                if (text.Length > 20_000)
                    break;
            }

            return new PdfReadResult
            {
                PageCount = document.NumberOfPages,
                FirstPageText = first,
                Text = text.ToString()
            };
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception)
        {
            throw new ArgumentException("PDF не удалось прочитать.");
        }
    }

    private static bool LooksLikePdf(byte[] content)
    {
        var window = Math.Min(content.Length, 1024);
        for (var index = 0; index < window - 4; index++)
        {
            if (content[index] == (byte)'%'
                && content[index + 1] == (byte)'P'
                && content[index + 2] == (byte)'D'
                && content[index + 3] == (byte)'F')
                return true;
        }

        return false;
    }
}
