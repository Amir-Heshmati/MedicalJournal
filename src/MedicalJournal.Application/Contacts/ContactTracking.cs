namespace MedicalJournal.Application.Contacts;

public sealed record ContactTracking(string Subject, DateTimeOffset Received, string? ReplyText, DateTimeOffset? RepliedAt);
