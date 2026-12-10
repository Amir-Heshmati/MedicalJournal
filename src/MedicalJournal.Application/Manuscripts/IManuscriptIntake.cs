using MedicalJournal.Application.Pagination;
using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Manuscripts;

public interface IManuscriptIntake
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
}
