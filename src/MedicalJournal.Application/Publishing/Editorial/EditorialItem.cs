using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Publishing.Editorial;

public record EditorialItem(int Id, string Title, PublicationKind Kind, PublicationStatus Status, string AuthorId, string? ReviewNote, string? PhotoAlt, NewsCategory? Category, string AuthorName, DateTimeOffset? ScheduledAt);
