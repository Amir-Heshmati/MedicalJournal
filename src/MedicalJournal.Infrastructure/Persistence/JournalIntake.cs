using System.Data;
using MedicalJournal.Application.Publishing;
using MedicalJournal.Domain.Content;
using Microsoft.EntityFrameworkCore;

namespace MedicalJournal.Infrastructure.Persistence;

public sealed class JournalIntake(JournalDbContext db, IAuthorAccounts authors, TimeProvider clock) : IJournalIntake
{
    public async Task<Guid> SubmitAsync(string name, string email, string title, string summary, string body, string? references, CancellationToken ct)
    {
        var item = new DeskSubmission(name, email, title, summary, body, references, clock.GetUtcNow());
        db.DeskSubmissions.Add(item);
        await db.SaveChangesAsync(ct);
        return item.Token;
    }

    public Task<SubmissionTracking?> TrackAsync(Guid token, CancellationToken ct)
        => db.DeskSubmissions.AsNoTracking().Where(x => x.Token == token)
            .Select(x => new SubmissionTracking(x.Status, x.DecisionNote, x.Title, x.Summary, x.Body, x.References)).SingleOrDefaultAsync(ct);

    public async Task<QueuePage<SubmissionRow>> SubmissionsAsync(string user, bool editor, SubmissionFilter filter, CancellationToken ct)
    {
        var query = db.DeskSubmissions.AsNoTracking().Where(x => editor || x.ReviewerId == user);
        if (filter.Status is { } status)
            query = query.Where(x => x.Status == status);
        if (editor && filter.Reviewer == "unassigned")
            query = query.Where(x => x.ReviewerId == null);
        else if (editor && !string.IsNullOrEmpty(filter.Reviewer))
            query = query.Where(x => x.ReviewerId == filter.Reviewer);
        if (!string.IsNullOrEmpty(filter.Query))
            query = query.Where(x => x.Title.Contains(filter.Query) || x.Summary.Contains(filter.Query));

        var total = await query.CountAsync(ct);
        var page = QueueWindow.From(total, filter.Page);
        var items = await query.OrderByDescending(x => x.Id).Skip(page.Offset).Take(QueueWindow.PageSize)
            .Select(x => new SubmissionRow(x.Id, x.Title, x.Status,
                db.AuthorProfiles.Where(profile => profile.UserId == x.ReviewerId).Select(profile => profile.DisplayName).FirstOrDefault()
                ?? db.Users.Where(account => account.Id == x.ReviewerId).Select(account => account.UserName).FirstOrDefault(),
                x.Received, x.ReviewDueOn)).ToListAsync(ct);
        return new QueuePage<SubmissionRow>(items, page.Number, page.TotalPages, total);
    }

    public Task<DeskSubmission?> SubmissionAsync(int id, string user, bool editor, CancellationToken ct)
        => db.DeskSubmissions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && (editor || x.ReviewerId == user), ct);

    public async Task<IReadOnlyList<SubmissionRoundHistory>> SubmissionHistoryAsync(int id, CancellationToken ct)
        => await (from round in db.SubmissionRounds.AsNoTracking()
                  where round.SubmissionId == id
                  orderby round.Number descending
                  select new SubmissionRoundHistory(round,
                      db.AuthorProfiles.Where(profile => profile.UserId == round.ReviewerId)
                          .Select(profile => profile.DisplayName).FirstOrDefault()
                      ?? db.Users.Where(user => user.Id == round.ReviewerId)
                          .Select(user => user.UserName).FirstOrDefault())).ToListAsync(ct);

    public async Task AssignAsync(int id, string reviewer, DateOnly dueOn, CancellationToken ct)
    {
        var item = await FindAsync(id, ct);
        if (await authors.FindAsync(reviewer, ct) is not { Disabled: false, IsReviewer: true })
            throw new InvalidOperationException("یک حساب داور فعال انتخاب کنید.");

        if (dueOn < DateOnly.FromDateTime(clock.GetLocalNow().DateTime))
            throw new InvalidOperationException("مهلت داوری نمی‌تواند قبل از امروز باشد.");

        item.Assign(reviewer, dueOn);
        await SaveChangesWithConcurrencyCheckAsync(ct);
    }

    public async Task ReviewAsync(int id, string reviewer, ReviewRecommendation recommendation, string note, CancellationToken ct)
    {
        var item = await FindAsync(id, ct);
        if (item.ReviewerId != reviewer)
            throw new KeyNotFoundException();

        item.Review(reviewer, recommendation, note, clock.GetUtcNow());
        await SaveChangesWithConcurrencyCheckAsync(ct);
    }

    public async Task RequestRevisionAsync(int id, string note, CancellationToken ct)
    {
        var item = await FindAsync(id, ct);
        item.RequestRevision(note, clock.GetUtcNow());
        await SaveChangesWithConcurrencyCheckAsync(ct);
    }

    public async Task ResubmitAsync(Guid token, string title, string summary, string body, string? references, CancellationToken ct)
    {
        var item = await db.DeskSubmissions.SingleOrDefaultAsync(x => x.Token == token, ct) ?? throw new KeyNotFoundException();
        db.SubmissionRounds.Add(item.Resubmit(title, summary, body, references, clock.GetUtcNow()));
        await SaveChangesWithConcurrencyCheckAsync(ct);
    }

    public async Task DecideAsync(int id, bool accept, int? issueId, string note, string editorId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var item = await FindAsync(id, ct);
        item.Decide(accept, note, clock.GetUtcNow());

        if (accept)
        {
            if (issueId is not int target || !await db.Issues.AnyAsync(x => x.Id == target && x.PublishedAt == null && x.ScheduledAt == null, ct))
                throw new InvalidOperationException("برای پذیرش مقاله، یک شماره باز انتخاب کنید.");

            var draft = new Publication(item.Title, item.Summary, item.Body, PublicationKind.Article, editorId, target, item.Name);
            draft.SetReferences(item.References);
            db.Publications.Add(draft);
        }

        await SaveChangesWithConcurrencyCheckAsync(ct);
        await transaction.CommitAsync(ct);
    }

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
        await SaveChangesWithConcurrencyCheckAsync(ct);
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

    private async Task<DeskSubmission> FindAsync(int id, CancellationToken ct)
        => await db.DeskSubmissions.FindAsync([id], ct) ?? throw new KeyNotFoundException();

    private async Task SaveChangesWithConcurrencyCheckAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new InvalidOperationException("وضعیت تغییر کرده است. صفحه را دوباره باز کنید."); }
    }
}
