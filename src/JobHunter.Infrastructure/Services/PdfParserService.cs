using System.Text;
using JobHunter.Application.Interfaces;
using UglyToad.PdfPig;

namespace JobHunter.Infrastructure.Services;

public class PdfParserService : IPdfParserService
{
    public async Task<string> ParseAsync(Stream pdfStream, CancellationToken ct = default)
    {
        using var memoryStream = new MemoryStream();
        await pdfStream.CopyToAsync(memoryStream, ct);
        memoryStream.Position = 0;

        return await Task.Run(() =>
        {
            var sb = new StringBuilder();
            using (var document = PdfDocument.Open(memoryStream))
            {
                foreach (var page in document.GetPages())
                {
                    sb.AppendLine(page.Text);
                }
            }
            return sb.ToString();
        }, ct);
    }
}