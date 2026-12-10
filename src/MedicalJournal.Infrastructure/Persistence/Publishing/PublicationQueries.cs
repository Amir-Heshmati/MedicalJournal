using MedicalJournal.Application.Publishing.Reading;
using MedicalJournal.Domain.Content;
using MedicalJournal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MedicalJournal.Infrastructure.Persistence.Publishing;

public sealed class PublicationQueries(JournalDbContext db) : IPublicationQueries
{
    private IQueryable<Publication> Published => db.Publications.AsNoTracking()
        .Where(x => x.Status == PublicationStatus.Published);

    public async Task<IReadOnlyList<PublicationItem>> LatestNewsAsync(int take, CancellationToken ct)
        => await PublishedNews.OrderByDescending(x => x.PublishedAt).ThenByDescending(x => x.Id).Take(take)
            .Select(x => new PublicationItem(x.Id, x.Title, x.Summary, x.Kind, x.PublishedAt, x.PhotoAlt, x.Category)).ToListAsync(ct);

    public async Task<NewsPage> BrowseNewsAsync(string? search, NewsCategory? category, int page, CancellationToken ct)
    {
        const int pageSize = 6;
        var query = PublishedNews;
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Title.Contains(search) || x.Summary.Contains(search));
        if (category is { } selected)
            query = query.Where(x => x.Category == selected);

        var total = await query.CountAsync(ct);
        var totalPages = (int)Math.Ceiling((double)total / pageSize);
        var number = Math.Clamp(page, 1, Math.Max(totalPages, 1));
        var items = await query.OrderByDescending(x => x.PublishedAt).ThenByDescending(x => x.Id)
            .Skip((number - 1) * pageSize).Take(pageSize)
            .Select(x => new PublicationItem(x.Id, x.Title, x.Summary, x.Kind, x.PublishedAt, x.PhotoAlt, x.Category))
            .ToListAsync(ct);
        return new NewsPage(items, number, totalPages, total);
    }

    public Task<PublicationDetail?> FindAsync(int id, CancellationToken ct)
        => Published.Where(x => x.Id == id)
            .Select(x => new PublicationDetail(new PublicationItem(x.Id, x.Title, x.Summary, x.Kind, x.PublishedAt, x.PhotoAlt, x.Category), x.Body,
                db.NewsChanges.Where(change => change.PublicationId == x.Id && change.Kind == NewsChangeKind.Correction)
                    .OrderByDescending(change => change.At).ThenByDescending(change => change.Id)
                    .Select(change => new PublicCorrection(change.Reason, change.At)).FirstOrDefault(),
                x.CreditedAuthor ?? db.AuthorProfiles.Where(profile => profile.UserId == x.AuthorId)
                    .Select(profile => profile.DisplayName).FirstOrDefault(), x.IssueId, x.References))
            .SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<IssueItem>> IssuesAsync(CancellationToken ct)
        => await PublishedIssues.OrderByDescending(x => x.Number).Select(x => new IssueItem(x.Id, x.Number, x.Title, x.PublishedAt, x.Cover != null, x.Pdf != null)).ToListAsync(ct);

    public async Task<IssueDetail?> IssueAsync(int id, CancellationToken ct)
    {
        var issue = await PublishedIssues.Where(x => x.Id == id).Select(x => new IssueItem(x.Id, x.Number, x.Title, x.PublishedAt, x.Cover != null, x.Pdf != null)).SingleOrDefaultAsync(ct);
        if (issue is null)
            return null;

        var items = await Published.Where(x => x.IssueId == id)
            .OrderBy(x => x.IssuePosition ?? int.MaxValue).ThenBy(x => x.Id)
            .Select(x => new IssueContentItem(x.Id, x.Title, x.Summary,
                x.CreditedAuthor ?? db.AuthorProfiles.Where(profile => profile.UserId == x.AuthorId)
                    .Select(profile => profile.DisplayName).FirstOrDefault())).ToListAsync(ct);

        return new IssueDetail(issue, items);
    }

    public async Task<IReadOnlyList<IssueArticleSearchHit>> SearchIssueArticlesAsync(string query, CancellationToken ct)
        => await (from article in Published
                  join issue in PublishedIssues on article.IssueId equals issue.Id
                  where article.Kind == PublicationKind.Article &&
                    (article.Title.Contains(query) || article.Summary.Contains(query) || article.Body.Contains(query))
                  orderby issue.Number descending, article.IssuePosition ?? int.MaxValue, article.Id
                  select new IssueArticleSearchHit(article.Id, article.Title, article.Summary, issue.Id, issue.Number))
                  .Take(50).ToListAsync(ct);

    private IQueryable<Publication> PublishedNews => Published.Where(x => x.Kind == PublicationKind.News);

    private IQueryable<Issue> PublishedIssues => db.Issues.AsNoTracking().Where(x => x.PublishedAt != null);
}
