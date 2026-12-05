namespace MedicalJournal.Application.Publishing;

public interface IIssueFileQueries
{
    Task<byte[]?> CoverAsync(int id, CancellationToken ct);
    Task<byte[]?> PdfAsync(int id, CancellationToken ct);
}
