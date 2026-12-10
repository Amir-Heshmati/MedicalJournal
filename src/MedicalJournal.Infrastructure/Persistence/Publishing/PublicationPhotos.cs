using MedicalJournal.Application.Publishing.Reading;
using MedicalJournal.Domain.Content;
using MedicalJournal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MedicalJournal.Infrastructure.Persistence.Publishing;

public sealed class PublicationPhotos(JournalDbContext db) : IPublicationPhotos
{
    public Task<PublicationPhoto?> FindPublishedAsync(int id, CancellationToken ct)
        => FindAsync(db.Publications.Where(x => x.Status == PublicationStatus.Published), id, ct);

    public Task<PublicationPhoto?> FindForEditorialAsync(int id, string userId, bool isEditor, CancellationToken ct)
        => FindAsync(db.Publications.Where(x => isEditor || x.AuthorId == userId), id, ct);

    private static Task<PublicationPhoto?> FindAsync(IQueryable<Publication> query, int id, CancellationToken ct)
        => query.AsNoTracking().Where(x => x.Id == id && x.PhotoBytes != null)
            .Select(x => new PublicationPhoto(x.PhotoBytes!, x.PhotoContentType!, x.PhotoAlt!))
            .SingleOrDefaultAsync(ct);
}
