using MedicalJournal.Application.Publishing.Scheduling;
using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Reporting;

public sealed record PublicationCount(PublicationKind Kind, PublicationStatus Status, int Total);
public sealed record SubmissionCount(SubmissionStatus Status, int Total);
public sealed record ScheduledRelease(ScheduleTarget Target, string Title, DateTimeOffset At);
public sealed record IssueTotals(int Open, int Published, int Scheduled);
public sealed record ContactTotals(int Unread, int AwaitingReply, int Replied);

public sealed record EditorialReport(
    IReadOnlyList<PublicationCount> Publications,
    IReadOnlyList<SubmissionCount> Submissions,
    int OverdueReviews,
    IssueTotals Issues,
    ContactTotals Contacts,
    int ScheduledNews,
    IReadOnlyList<ScheduledRelease> NextReleases)
{
    public int PublicationTotal(PublicationKind kind, PublicationStatus status)
        => Publications.FirstOrDefault(row => row.Kind == kind && row.Status == status)?.Total ?? 0;

    public int SubmissionTotal(SubmissionStatus status)
        => Submissions.FirstOrDefault(row => row.Status == status)?.Total ?? 0;
}

public interface IEditorialReports
{
    Task<EditorialReport> OverviewAsync(CancellationToken ct);
}
