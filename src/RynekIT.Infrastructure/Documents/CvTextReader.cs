using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using RynekIT.Application.Abstractions;
using UglyToad.PdfPig;

namespace RynekIT.Infrastructure.Documents;

internal sealed class CvTextReader : ICvTextReader
{
    public async Task<string> ReadTextAsync(Stream content, string fileName, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;

        string text;
        try
        {
            text = Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".pdf" => ReadPdf(buffer),
                ".docx" => ReadDocx(buffer),
                ".txt" => ReadTxt(buffer),
                _ => throw new UnreadableCvFileException("Nieobsługiwany format pliku."),
            };
        }
        catch (Exception exception) when (exception is not UnreadableCvFileException)
        {
            throw new UnreadableCvFileException("Nie udało się odczytać pliku. Sprawdź, czy nie jest uszkodzony ani zabezpieczony hasłem.", exception);
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new UnreadableCvFileException("W pliku nie ma tekstu. Jeśli to skan, wgraj CV jako PDF z tekstem albo DOCX.");
        }

        return text;
    }

    private static string ReadPdf(Stream stream)
    {
        using var document = PdfDocument.Open(stream);
        return string.Join('\n', document.GetPages().Select(page => string.Join(' ', page.GetWords().Select(word => word.Text))));
    }

    private static string ReadDocx(Stream stream)
    {
        using var document = WordprocessingDocument.Open(stream, false);
        var body = document.MainDocumentPart?.Document?.Body;
        return body is null ? string.Empty : string.Join('\n', body.Descendants<Paragraph>().Select(paragraph => paragraph.InnerText));
    }

    private static string ReadTxt(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }
}
