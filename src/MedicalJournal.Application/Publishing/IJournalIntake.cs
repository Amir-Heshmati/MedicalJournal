using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Publishing;

public sealed record SubmissionRoundHistory(SubmissionRound Round, string? ReviewerName);
public sealed record SubmissionRow(int Id, string Title, SubmissionStatus Status, string? ReviewerName, DateTimeOffset Received, DateOnly? ReviewDueOn);
public sealed record ContactTracking(string Subject, DateTimeOffset Received, string? ReplyText, DateTimeOffset? RepliedAt);

public sealed record SubmissionTracking(SubmissionStatus Status, string? DecisionNote, string Title, string Summary, string Body, string? References);
public sealed record IssueArticleSearchHit(int Id, string Title, string Summary, int IssueId, int IssueNumber);

public interface IJournalIntake
{
    Task<Guid> SubmitAsync(string name, string email, string title, string summary, string body, string? references, CancellationToken ct);
    Task<SubmissionTracking?> TrackAsync(Guid token, CancellationToken ct);
    Task<QueuePage<SubmissionRow>> SubmissionsAsync(string user, bool editor, SubmissionFilter filter, CancellationToken ct);
    Task<DeskSubmission?> SubmissionAsync(int id, string user, bool editor, CancellationToken ct);
    Task<IReadOnlyList<SubmissionRoundHistory>> SubmissionHistoryAsync(int id, CancellationToken ct);
    Task AssignAsync(int id, string reviewer, DateOnly dueOn, CancellationToken ct);
    Task ReviewAsync(int id, string reviewer, ReviewRecommendation recommendation, string note, CancellationToken ct);
    Task RequestRevisionAsync(int id, string note, CancellationToken ct);
    Task ResubmitAsync(Guid token, string title, string summary, string body, string? references, CancellationToken ct);
    Task DecideAsync(int id, bool accept, int? issueId, string note, string editorId, CancellationToken ct);
    Task<Guid> ContactAsync(string name, string email, string subject, string body, CancellationToken ct);
    Task<ContactTracking?> TrackContactAsync(Guid token, CancellationToken ct);
    Task<int> UnreadContactsAsync(CancellationToken ct);
    Task ReplyToContactAsync(int id, string reply, CancellationToken ct);
    Task<QueuePage<ContactMessage>> MessagesAsync(int requestedPage, CancellationToken ct);
    Task MarkReadAsync(int id, CancellationToken ct);
}
