using MedicalJournal.Application.Accounts;
using MedicalJournal.Application.Pagination;
using MedicalJournal.Application.Publishing.News;
using MedicalJournal.Application.Publishing.Reading;
using MedicalJournal.Application.Publishing.Scheduling;
using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Publishing.Editorial;

public interface IEditorialStore
{
    Task<QueuePage<EditorialItem>> DeskAsync(string user, bool editor, DeskFilter filter, CancellationToken ct);
    Task<IReadOnlyList<QueuePerson>> DeskAuthorsAsync(CancellationToken ct);
    Task<IReadOnlyList<IssueItem>> OpenIssuesAsync(CancellationToken ct);
    Task<Publication?> PublicationAsync(int id, CancellationToken ct);
    Task<Issue?> IssueAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<Publication>> ContentsAsync(int id, CancellationToken ct);
    Task<bool> IssueNumberExistsAsync(int number, CancellationToken ct);
    void Add(Publication publication);
    void Add(Issue issue);
    void Add(NewsChange change);
    Task<IReadOnlyList<NewsHistoryItem>> NewsHistoryAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<ScheduleTarget>> DueSchedulesAsync(DateTimeOffset now, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
    Task InTransactionAsync(Func<Task> work, CancellationToken ct);
}
