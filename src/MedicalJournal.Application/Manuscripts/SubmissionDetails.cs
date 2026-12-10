using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Manuscripts;

public sealed record SubmissionRoundHistory(SubmissionRound Round, string? ReviewerName);

public sealed record SubmissionRow(int Id, string Title, SubmissionStatus Status, string? ReviewerName, DateTimeOffset Received, DateOnly? ReviewDueOn);

public sealed record SubmissionTracking(SubmissionStatus Status, string? DecisionNote, string Title, string Summary, string Body, string? References);
