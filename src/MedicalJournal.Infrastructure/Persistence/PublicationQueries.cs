using MedicalJournal.Application.Publishing;
using MedicalJournal.Domain.Content;
using Microsoft.EntityFrameworkCore;

namespace MedicalJournal.Infrastructure.Persistence;

public sealed class PublicationQueries(JournalDbContext db) : IPublicationQueries
{
    private IQueryable<Publication> Published => db.Publications.AsNoTracking()
        .Where(x => x.Status == PublicationStatus.Published);

    public async Task<IReadOnlyList<PublicationItem>> BrowseAsync(PublicationKind? kind, string? search, int take, CancellationToken ct)
    {
        var query = Published;
        if (kind is not null)
            query = query.Where(x => x.Kind == kind);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Title.Contains(search) || x.Summary.Contains(search));

        return await query.OrderByDescending(x => x.PublishedAt).ThenByDescending(x => x.Id).Take(take)
            .Select(x => new PublicationItem(x.Id, x.Title, x.Summary, x.Kind, x.PublishedAt, x.PhotoAlt)).ToListAsync(ct);
    }

    public Task<PublicationDetail?> FindAsync(int id, CancellationToken ct)
        => Published.Where(x => x.Id == id)
            .Select(x => new PublicationDetail(new PublicationItem(x.Id, x.Title, x.Summary, x.Kind, x.PublishedAt, x.PhotoAlt), x.Body))
            .SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<IssueItem>> IssuesAsync(CancellationToken ct)
        => await PublishedIssues.OrderByDescending(x => x.Number).Select(x => new IssueItem(x.Id, x.Number, x.Title, x.PublishedAt, x.Cover != null, x.Pdf != null)).ToListAsync(ct);

    public async Task<IssueDetail?> IssueAsync(int id, CancellationToken ct)
    {
        var issue = await PublishedIssues.Where(x => x.Id == id).Select(x => new IssueItem(x.Id, x.Number, x.Title, x.PublishedAt, x.Cover != null, x.Pdf != null)).SingleOrDefaultAsync(ct);
        if (issue is null)
            return null;

        var items = await Published.Where(x => x.IssueId == id).OrderBy(x => x.Id)
            .Select(x => new PublicationItem(x.Id, x.Title, x.Summary, x.Kind, x.PublishedAt, x.PhotoAlt)).ToListAsync(ct);

        return new IssueDetail(issue, items);
    }

    private IQueryable<Issue> PublishedIssues => db.Issues.AsNoTracking().Where(x => x.PublishedAt != null);
}
