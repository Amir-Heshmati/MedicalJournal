using MedicalJournal.Application.Publishing.Issues;
using MedicalJournal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MedicalJournal.Infrastructure.Persistence.Publishing;

public sealed class IssueFileQueries(JournalDbContext db) : IIssueFileQueries
{
    public Task<byte[]?> CoverAsync(int id, CancellationToken ct)
        => db.Issues.AsNoTracking().Where(x => x.Id == id && x.PublishedAt != null)
            .Select(x => x.Cover).SingleOrDefaultAsync(ct);

    public Task<byte[]?> PdfAsync(int id, CancellationToken ct)
        => db.Issues.AsNoTracking().Where(x => x.Id == id && x.PublishedAt != null)
            .Select(x => x.Pdf).SingleOrDefaultAsync(ct);
}
