namespace JobHunter.Application.Interfaces;

public interface IPdfParserService
{
    Task<string> ParseAsync(Stream pdfStream, CancellationToken ct = default);
}
