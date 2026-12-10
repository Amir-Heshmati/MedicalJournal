using MedicalJournal.Application.Contacts;
using MedicalJournal.Application.Pagination;
using MedicalJournal.Domain.Content;
using MedicalJournal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MedicalJournal.Infrastructure.Persistence.Contacts;

public sealed class ContactInbox(JournalDbContext db, TimeProvider clock) : IContactInbox
{
    public async Task<Guid> ContactAsync(string name, string email, string subject, string body, CancellationToken ct)
    {
        var message = new ContactMessage(name, email, subject, body, clock.GetUtcNow());
        db.ContactMessages.Add(message);
        await db.SaveChangesAsync(ct);
        return message.TrackingToken!.Value;
    }

    public Task<ContactTracking?> TrackContactAsync(Guid token, CancellationToken ct)
        => db.ContactMessages.AsNoTracking().Where(x => x.TrackingToken == token)
            .Select(x => new ContactTracking(x.Subject, x.Received, x.ReplyText, x.RepliedAt)).SingleOrDefaultAsync(ct);

    public Task<int> UnreadContactsAsync(CancellationToken ct)
        => db.ContactMessages.CountAsync(x => x.ReadAt == null, ct);

    public async Task ReplyToContactAsync(int id, string reply, CancellationToken ct)
    {
        var item = await db.ContactMessages.FindAsync([id], ct) ?? throw new KeyNotFoundException();
        item.Reply(reply, clock.GetUtcNow());
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new InvalidOperationException("وضعیت تغییر کرده است. صفحه را دوباره باز کنید."); }
    }

    public async Task<QueuePage<ContactMessage>> MessagesAsync(int requestedPage, CancellationToken ct)
    {
        var query = db.ContactMessages.AsNoTracking();
        var total = await query.CountAsync(ct);
        var page = QueueWindow.From(total, requestedPage);
        var items = await query.OrderBy(x => x.ReadAt != null).ThenByDescending(x => x.Id)
            .Skip(page.Offset).Take(QueueWindow.PageSize).ToListAsync(ct);
        return new QueuePage<ContactMessage>(items, page.Number, page.TotalPages, total);
    }

    public async Task MarkReadAsync(int id, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var message = db.ContactMessages.Where(x => x.Id == id);
        var updated = await message.Where(x => x.ReadAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.ReadAt, now), ct);
        if (updated == 0 && !await message.AnyAsync(ct))
            throw new KeyNotFoundException();
    }
}
