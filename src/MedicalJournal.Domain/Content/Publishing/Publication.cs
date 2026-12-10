namespace MedicalJournal.Domain.Content;

public enum PublicationKind { News, Article }
public enum PublicationStatus { Draft, InReview, Approved, Published, Withdrawn }

public sealed class Publication
{
    private Publication() { }

    public Publication(string title, string summary, string body, PublicationKind kind, string authorId, int? issueId, string? creditedAuthor = null)
    {
        if ((kind == PublicationKind.Article) != issueId.HasValue)
            throw new ArgumentException("مطالب نشریه باید شماره داشته باشند.");

        Title = title.Trim();
        Summary = summary.Trim();
        Body = body.Trim();
        Kind = kind;
        AuthorId = authorId;
        IssueId = issueId;
        CreditedAuthor = creditedAuthor?.Trim();
    }

    public byte[]? PhotoBytes { get; private set; }
    public string? PhotoContentType { get; private set; }
    public string? CreditedAuthor { get; private set; }
    public string? References { get; private set; }

    public void SetReferences(string? references)
    {
        if (Status != PublicationStatus.Draft || references?.Length > 6000)
            throw new InvalidOperationException("منابع پیش‌نویس باید حداکثر ۶۰۰۰ نویسه باشند.");

        References = string.IsNullOrWhiteSpace(references) ? null : references.Trim();
    }

    public string? PhotoAlt { get; private set; }

    public void EditPhoto(PublicationPhoto? photo, string? alt, bool remove)
    {
        if (Kind != PublicationKind.News || Status != PublicationStatus.Draft)
            throw new InvalidOperationException("عکس فقط برای پیش‌نویس خبر قابل تغییر است.");

        if (remove)
        {
            if (photo is not null)
                throw new InvalidOperationException("حذف عکس و انتخاب عکس تازه را هم‌زمان انجام ندهید.");

            PhotoBytes = null;
            PhotoContentType = null;
            PhotoAlt = null;
            return;
        }

        if (photo is null && PhotoBytes is null)
        {
            if (!string.IsNullOrWhiteSpace(alt))
                throw new InvalidOperationException("برای ثبت توضیح عکس، ابتدا عکس انتخاب کنید.");

            return;
        }

        var description = (photo?.Alt ?? alt)?.Trim();
        if (string.IsNullOrEmpty(description) || description.Length > PublicationPhoto.MaximumAltLength)
            throw new InvalidOperationException("توضیح عکس را حداکثر در ۱۸۰ نویسه وارد کنید.");

        if (photo is not null)
        {
            if (PublicationPhoto.DetectContentType(photo.Bytes) != photo.ContentType)
                throw new InvalidOperationException("نوع یا اندازه عکس معتبر نیست.");

            PhotoBytes = photo.Bytes;
            PhotoContentType = photo.ContentType;
        }

        PhotoAlt = description;
    }

    public NewsCategory? Category { get; private set; }

    public void Categorize(NewsCategory? category)
    {
        if (Kind != PublicationKind.News || Status != PublicationStatus.Draft)
            throw new InvalidOperationException("دسته فقط برای پیش‌نویس خبر قابل تغییر است.");

        if (category is { } selected && !Enum.IsDefined(selected))
            throw new InvalidOperationException("دسته خبر معتبر نیست.");

        Category = category;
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
    public int? IssuePosition { get; private set; }

    internal void SetIssuePosition(int position) => IssuePosition = position;

    public int? IssueId { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public DateTimeOffset? ScheduledAt { get; private set; }
    public byte[] Version { get; private set; } = [];

    public NewsChange Correct(string title, string summary, string body, string reason, string editorId, DateTimeOffset at)
    {
        EnsurePublishedNews();
        if (Title == title.Trim() && Summary == summary.Trim() && Body == body.Trim())
            throw new InvalidOperationException("برای ثبت اصلاح، بخشی از متن خبر را تغییر دهید.");

        var change = new NewsChange(this, NewsChangeKind.Correction, reason, editorId, at);
        Title = title.Trim();
        Summary = summary.Trim();
        Body = body.Trim();
        return change;
    }

    public NewsChange Withdraw(string reason, string editorId, DateTimeOffset at)
    {
        EnsurePublishedNews();
        var change = new NewsChange(this, NewsChangeKind.Withdrawal, reason, editorId, at);
        Status = PublicationStatus.Withdrawn;
        return change;
    }

    public void EnsurePublishedNews()
    {
        if (Kind != PublicationKind.News || Status != PublicationStatus.Published)
            throw new InvalidOperationException("این عملیات فقط برای خبر منتشرشده مجاز است.");
    }

    public void Submit() => Transition(PublicationStatus.Draft, PublicationStatus.InReview);
    public void Approve() => Transition(PublicationStatus.InReview, PublicationStatus.Approved);

    public void SetSchedule(DateTimeOffset? at)
    {
        if (Kind != PublicationKind.News || Status != PublicationStatus.Approved)
            throw new InvalidOperationException("فقط خبر تأییدشده قابل زمان‌بندی است.");

        ScheduledAt = at;
    }

    public void Publish(DateTimeOffset now)
    {
        Transition(PublicationStatus.Approved, PublicationStatus.Published);
        PublishedAt = now;
        ScheduledAt = null;
    }

    private void Transition(PublicationStatus from, PublicationStatus to)
    {
        if (Status != from)
            throw new InvalidOperationException("این عملیات برای وضعیت فعلی مطلب مجاز نیست.");

        Status = to;
    }
}
