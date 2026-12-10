using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Publishing.Drafts;

public record DraftEdit(string Title, string Summary, string Body, PublicationKind Kind, string? PhotoAlt, NewsCategory? Category, string? References);

public record DraftChanges(string Title, string Summary, string Body, PublicationPhoto? Photo, string? PhotoAlt, bool RemovePhoto, NewsCategory? Category, string? References);

public record DraftInput(string Title, string Summary, string Body, PublicationKind Kind, int? IssueId, PublicationPhoto? Photo, NewsCategory? Category, string? References);

public enum EditorialAction { Submit, Approve, Publish }
