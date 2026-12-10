using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Manuscripts;

public sealed record SubmissionFilter(string? Query, SubmissionStatus? Status, string? Reviewer, int Page);
