using System.Data;
using MedicalJournal.Application.Accounts;
using MedicalJournal.Application.Pagination;
using MedicalJournal.Application.Publishing.Editorial;
using MedicalJournal.Application.Publishing.News;
using MedicalJournal.Application.Publishing.Reading;
using MedicalJournal.Application.Publishing.Scheduling;
using MedicalJournal.Domain.Content;
using MedicalJournal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MedicalJournal.Infrastructure.Persistence.Publishing;

public sealed class EditorialStore(JournalDbContext db) : IEditorialStore
{
    public async Task<QueuePage<EditorialItem>> DeskAsync(string user, bool editor, DeskFilter filter, CancellationToken ct)
    {
        var query = db.Publications.AsNoTracking().Where(x => editor || x.AuthorId == user);
        if (filter.ActiveOnly && filter.Status is null)
            query = query.Where(x => x.Status != PublicationStatus.Published && x.Status != PublicationStatus.Withdrawn);
        if (filter.Kind is { } kind)
            query = query.Where(x => x.Kind == kind);
        if (filter.Status is { } status)
            query = query.Where(x => x.Status == status);
        if (editor && !string.IsNullOrEmpty(filter.Author))
            query = query.Where(x => x.AuthorId == filter.Author);
        if (!string.IsNullOrEmpty(filter.Query))
            query = query.Where(x => x.Title.Contains(filter.Query) || x.Summary.Contains(filter.Query));

        var total = await query.CountAsync(ct);
        var page = QueueWindow.From(total, filter.Page);
        var items = await query.OrderByDescending(x => x.Id).Skip(page.Offset).Take(QueueWindow.PageSize)
            .Select(x => new EditorialItem(x.Id, x.Title, x.Kind, x.Status, x.AuthorId, x.ReviewNote, x.PhotoAlt, x.Category,
                db.AuthorProfiles.Where(profile => profile.UserId == x.AuthorId).Select(profile => profile.DisplayName).FirstOrDefault()
                ?? db.Users.Where(account => account.Id == x.AuthorId).Select(account => account.UserName).FirstOrDefault()
                ?? "تیم نشریه", x.ScheduledAt)).ToListAsync(ct);
        return new QueuePage<EditorialItem>(items, page.Number, page.TotalPages, total);
    }

    public async Task<IReadOnlyList<QueuePerson>> DeskAuthorsAsync(CancellationToken ct)
        => await (from user in db.Users.AsNoTracking()
                  where db.Publications.Any(item => item.AuthorId == user.Id)
                  join person in db.AuthorProfiles on user.Id equals person.UserId into people
                  from person in people.DefaultIfEmpty()
                  orderby person.DisplayName ?? user.UserName, user.Id
                  select new QueuePerson(user.Id, person.DisplayName ?? user.UserName!)).ToListAsync(ct);

    public async Task<IReadOnlyList<IssueItem>> OpenIssuesAsync(CancellationToken ct)
        => await db.Issues.AsNoTracking().Where(x => x.PublishedAt == null).OrderByDescending(x => x.Number)
            .Select(x => new IssueItem(x.Id, x.Number, x.Title, x.PublishedAt, x.Cover != null, x.Pdf != null, x.ScheduledAt)).ToListAsync(ct);

    public Task<Publication?> PublicationAsync(int id, CancellationToken ct)
        => db.Publications.SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<Issue?> IssueAsync(int id, CancellationToken ct)
        => db.Issues.SingleOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<Publication>> ContentsAsync(int id, CancellationToken ct)
        => await db.Publications.Where(x => x.IssueId == id)
            .OrderBy(x => x.IssuePosition ?? int.MaxValue).ThenBy(x => x.Id).ToListAsync(ct);

    public Task<bool> IssueNumberExistsAsync(int number, CancellationToken ct)
        => db.Issues.AnyAsync(x => x.Number == number, ct);

    public void Add(Publication publication) => db.Publications.Add(publication);
    public void Add(Issue issue) => db.Issues.Add(issue);
    public void Add(NewsChange change) => db.NewsChanges.Add(change);

    public async Task<IReadOnlyList<NewsHistoryItem>> NewsHistoryAsync(int id, CancellationToken ct)
        => await (from change in db.NewsChanges.AsNoTracking()
                  where change.PublicationId == id
                  join editor in db.Users on change.EditorId equals editor.Id into editors
                  from editor in editors.DefaultIfEmpty()
                  orderby change.At descending, change.Id descending
                  select new NewsHistoryItem(change.Kind, change.Reason, change.At, editor.UserName ?? change.EditorId,
                      change.PreviousTitle, change.PreviousSummary, change.PreviousBody)).ToListAsync(ct);


    public async Task<IReadOnlyList<ScheduleTarget>> DueSchedulesAsync(DateTimeOffset now, CancellationToken ct)
    {
        var news = db.Publications.Where(x => x.ScheduledAt <= now)
            .Select(x => new { x.ScheduledAt, Kind = ScheduleKind.News, x.Id });
        var issues = db.Issues.Where(x => x.ScheduledAt <= now)
            .Select(x => new { x.ScheduledAt, Kind = ScheduleKind.Issue, x.Id });
        return await news.Concat(issues).OrderBy(x => x.ScheduledAt).ThenBy(x => x.Kind).ThenBy(x => x.Id)
            .Select(x => new ScheduleTarget(x.Kind, x.Id)).ToListAsync(ct);
    }

    public async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new InvalidOperationException("اطلاعات تغییر کرده است. صفحه را دوباره باز کنید.", ex);
        }
    }

    public async Task InTransactionAsync(Func<Task> work, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await work();
        await transaction.CommitAsync(ct);
    }
}
