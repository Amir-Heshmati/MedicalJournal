using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Publishing.Reading;

public record PublicationItem(int Id, string Title, string Summary, PublicationKind Kind, DateTimeOffset? PublishedAt, string? PhotoAlt, NewsCategory? Category);

public record PublicationDetail(PublicationItem Item, string Body, PublicCorrection? Correction, string? AuthorName, int? IssueId, string? References);

public sealed record PublicCorrection(string Reason, DateTimeOffset At);

public sealed record NewsPage(IReadOnlyList<PublicationItem> Items, int Number, int TotalPages, int TotalItems);

public record IssueItem(int Id, int Number, string Title, DateTimeOffset? PublishedAt, bool HasCover, bool HasPdf, DateTimeOffset? ScheduledAt = null);

public record IssueContentItem(int Id, string Title, string Summary, string? AuthorName);

public record IssueDetail(IssueItem Issue, IReadOnlyList<IssueContentItem> Contents);
