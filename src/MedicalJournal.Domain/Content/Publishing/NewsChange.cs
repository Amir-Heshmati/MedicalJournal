namespace MedicalJournal.Domain.Content;

public enum NewsChangeKind { Correction, Withdrawal }

public sealed class NewsChange
{
    private NewsChange() { }

    internal NewsChange(Publication publication, NewsChangeKind kind, string reason, string editorId, DateTimeOffset at)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 600)
            throw new InvalidOperationException("دلیل را حداکثر در ۶۰۰ نویسه وارد کنید.");

        PublicationId = publication.Id;
        Kind = kind;
        Reason = reason.Trim();
        EditorId = editorId;
        At = at;
        PreviousTitle = publication.Title;
        PreviousSummary = publication.Summary;
        PreviousBody = publication.Body;
    }

    public int Id { get; private set; }
    public int PublicationId { get; private set; }
    public NewsChangeKind Kind { get; private set; }
    public string Reason { get; private set; } = "";
    public string EditorId { get; private set; } = "";
    public DateTimeOffset At { get; private set; }
    public string PreviousTitle { get; private set; } = "";
    public string PreviousSummary { get; private set; } = "";
    public string PreviousBody { get; private set; } = "";
}
