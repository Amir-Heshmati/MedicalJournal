using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Publishing.Reading;

public interface IPublicationQueries
{
    Task<IReadOnlyList<PublicationItem>> LatestNewsAsync(int take, CancellationToken ct);
    Task<NewsPage> BrowseNewsAsync(string? search, NewsCategory? category, int page, CancellationToken ct);
    Task<IReadOnlyList<IssueArticleSearchHit>> SearchIssueArticlesAsync(string query, CancellationToken ct);
    Task<PublicationDetail?> FindAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<IssueItem>> IssuesAsync(CancellationToken ct);
    Task<IssueDetail?> IssueAsync(int id, CancellationToken ct);
}
