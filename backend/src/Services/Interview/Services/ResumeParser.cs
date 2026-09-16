using InterviewService.Exceptions;
using System.Text;
using DocumentFormat.OpenXml.Packaging;
using UglyToad.PdfPig;

namespace InterviewService.Services;

public static class ResumeParser
{
    public static async Task<string> ExtractTextAsync(Microsoft.AspNetCore.Http.IFormFile file)
    {
        if (file == null || file.Length == 0)
            return string.Empty;

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        switch (extension)
        {
            case ".txt":
                return await ReadTextFileAsync(file);
            case ".pdf":
                return ReadPdfFile(file);
            case ".docx":
                return ReadDocxFile(file);
            default:
                throw new ValidationException($"File extension {extension} is not supported.");
        }
    }

    private static async Task<string> ReadTextFileAsync(Microsoft.AspNetCore.Http.IFormFile file)
    {
        using var reader = new StreamReader(file.OpenReadStream());
        return await reader.ReadToEndAsync();
    }

    private static string ReadPdfFile(Microsoft.AspNetCore.Http.IFormFile file)
    {
        using var stream = file.OpenReadStream();
        using var document = PdfDocument.Open(stream);
        var sb = new StringBuilder();
        foreach (var page in document.GetPages())
        {
            sb.AppendLine(page.Text);
        }
        return sb.ToString();
    }

    private static string ReadDocxFile(Microsoft.AspNetCore.Http.IFormFile file)
    {
        using var stream = file.OpenReadStream();
        using var doc = WordprocessingDocument.Open(stream, false);
        var body = doc.MainDocumentPart?.Document?.Body;
        return body?.InnerText ?? string.Empty;
    }
}
