using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Publishing.Editorial;

public sealed record DeskFilter(string? Query, PublicationStatus? Status, string? Author, int Page);
