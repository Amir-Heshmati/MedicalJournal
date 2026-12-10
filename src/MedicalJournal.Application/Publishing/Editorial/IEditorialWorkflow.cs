using MedicalJournal.Application.Accounts;
using MedicalJournal.Application.Pagination;
using MedicalJournal.Application.Publishing.Drafts;
using MedicalJournal.Application.Publishing.Issues;
using MedicalJournal.Application.Publishing.News;
using MedicalJournal.Application.Publishing.Reading;
using MedicalJournal.Application.Publishing.Scheduling;
using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Publishing.Editorial;

public interface IEditorialWorkflow
{
    Task<QueuePage<EditorialItem>> DeskAsync(string user, bool editor, DeskFilter filter, CancellationToken ct);
    Task<IReadOnlyList<QueuePerson>> DeskAuthorsAsync(CancellationToken ct);
    Task<IReadOnlyList<IssueItem>> OpenIssuesAsync(CancellationToken ct);
    Task<DraftEdit> DraftAsync(int id, string user, CancellationToken ct);
    Task EditDraftAsync(int id, string user, DraftChanges input, CancellationToken ct);
    Task RequestRevisionAsync(int id, string note, CancellationToken ct);
    Task SetIssueFilesAsync(int id, byte[]? cover, byte[]? pdf, CancellationToken ct);
    Task CreateDraftAsync(DraftInput input, string user, CancellationToken ct);
    Task ChangeAsync(int id, EditorialAction action, string user, bool editor, CancellationToken ct, PublicationStatus? status = null);
    Task CreateIssueAsync(int number, string title, CancellationToken ct);
    Task<PublishedNewsEdit> PublishedNewsAsync(int id, CancellationToken ct);
    Task CorrectNewsAsync(int id, string version, string title, string summary, string body, string reason, string editorId, CancellationToken ct);
    Task WithdrawNewsAsync(int id, string version, string reason, string editorId, CancellationToken ct);
    Task<IssuePreview> PreviewIssueAsync(int id, CancellationToken ct);
    Task MoveIssueArticleAsync(int id, int articleId, bool earlier, CancellationToken ct);
    Task PublishIssueAsync(int id, CancellationToken ct);
    Task<PublicationSchedule> ScheduleAsync(ScheduleTarget target, CancellationToken ct);
    Task SetScheduleAsync(ScheduleTarget target, DateTimeOffset? at, CancellationToken ct);
    Task<IReadOnlyList<ScheduleTarget>> DueSchedulesAsync(CancellationToken ct);
    Task PublishDueAsync(ScheduleTarget target, CancellationToken ct);
}
