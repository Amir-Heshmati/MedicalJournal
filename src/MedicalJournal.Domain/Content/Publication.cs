namespace MedicalJournal.Domain.Content;

public enum PublicationKind { News, Article }
public enum PublicationStatus { Draft, InReview, Approved, Published }

public sealed class Publication
{
    private Publication() { }

    public Publication(string title, string summary, string body, PublicationKind kind, string authorId, int? issueId)
    {
        if ((kind == PublicationKind.Article) != issueId.HasValue)
            throw new ArgumentException("مطالب نشریه باید شماره داشته باشند.");

        Title = title.Trim();
        Summary = summary.Trim();
        Body = body.Trim();
        Kind = kind;
        AuthorId = authorId;
        IssueId = issueId;
    }

    public string? ReviewNote { get; private set; }

    public void RequestRevision(string note)
    {
        if (string.IsNullOrWhiteSpace(note))
            throw new InvalidOperationException("دلیل درخواست اصلاح را وارد کنید.");

        Transition(PublicationStatus.InReview, PublicationStatus.Draft);
        ReviewNote = note.Trim();
    }

    public void Edit(string title, string summary, string body)
    {
        if (Status != PublicationStatus.Draft)
            throw new InvalidOperationException("فقط پیش‌نویس قابل ویرایش است.");

        Title = title.Trim();
        Summary = summary.Trim();
        Body = body.Trim();
    }

    public int Id { get; private set; }
    public string Title { get; private set; } = "";
    public string Summary { get; private set; } = "";
    public string Body { get; private set; } = "";
    public PublicationKind Kind { get; private set; }
    public PublicationStatus Status { get; private set; }
    public string AuthorId { get; private set; } = "";
    public int? IssueId { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public byte[] Version { get; private set; } = [];

    public void Submit() => Transition(PublicationStatus.Draft, PublicationStatus.InReview);
    public void Approve() => Transition(PublicationStatus.InReview, PublicationStatus.Approved);

    public void Publish(DateTimeOffset now)
    {
        Transition(PublicationStatus.Approved, PublicationStatus.Published);
        PublishedAt = now;
    }

    private void Transition(PublicationStatus from, PublicationStatus to)
    {
        if (Status != from)
            throw new InvalidOperationException("این عملیات برای وضعیت فعلی مطلب مجاز نیست.");

        Status = to;
    }
}
