using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Publishing;

public sealed record DeskFilter(string? Query, PublicationStatus? Status, string? Author, int Page);
public sealed record SubmissionFilter(string? Query, SubmissionStatus? Status, string? Reviewer, int Page);
public sealed record QueuePerson(string Id, string Name);

public sealed record QueuePage<T>(IReadOnlyList<T> Items, int Number, int TotalPages, int TotalItems);

public readonly record struct QueueWindow(int Number, int TotalPages)
{
    public const int PageSize = 10;
    public int Offset => (Number - 1) * PageSize;

    public static QueueWindow From(int total, int requested)
    {
        var pages = (int)Math.Ceiling((double)total / PageSize);
        return new QueueWindow(Math.Clamp(requested, 1, Math.Max(1, pages)), pages);
    }
}
