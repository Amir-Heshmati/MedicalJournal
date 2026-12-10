using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Publishing.Scheduling;

public enum ScheduleKind { News, Issue }

public sealed record ScheduleTarget(ScheduleKind Kind, int Id);

public sealed record PublicationSchedule(ScheduleTarget Target, string Title, DateTimeOffset? At);
