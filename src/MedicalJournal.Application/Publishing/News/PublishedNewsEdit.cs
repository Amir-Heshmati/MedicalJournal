using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Publishing.News;

public sealed record NewsHistoryItem(NewsChangeKind Kind, string Reason, DateTimeOffset At, string Editor, string PreviousTitle, string PreviousSummary, string PreviousBody);

public sealed record PublishedNewsEdit(int Id, string Title, string Summary, string Body, string Version, PublicationStatus Status, IReadOnlyList<NewsHistoryItem> History);
