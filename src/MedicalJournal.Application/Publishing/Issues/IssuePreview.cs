using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Publishing.Issues;

public sealed record IssuePreviewItem(int Id, string Title, string Summary, PublicationStatus Status);

public sealed record IssuePreview(int Id, int Number, string Title, IReadOnlyList<IssuePreviewItem> Contents, DateTimeOffset? ScheduledAt)
{
    public bool CanPublish => Contents.Count > 0 && Contents.All(x => x.Status == PublicationStatus.Approved);
}
