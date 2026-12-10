using MedicalJournal.Application.Pagination;
using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Contacts;

public interface IContactInbox
{
    Task<Guid> ContactAsync(string name, string email, string subject, string body, CancellationToken ct);
    Task<ContactTracking?> TrackContactAsync(Guid token, CancellationToken ct);
    Task<int> UnreadContactsAsync(CancellationToken ct);
    Task ReplyToContactAsync(int id, string reply, CancellationToken ct);
    Task<QueuePage<ContactMessage>> MessagesAsync(int requestedPage, CancellationToken ct);
    Task MarkReadAsync(int id, CancellationToken ct);
}
