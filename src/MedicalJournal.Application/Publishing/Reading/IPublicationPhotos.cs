using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Publishing.Reading;

public interface IPublicationPhotos
{
    Task<PublicationPhoto?> FindPublishedAsync(int id, CancellationToken ct);
    Task<PublicationPhoto?> FindForEditorialAsync(int id, string userId, bool isEditor, CancellationToken ct);
}
