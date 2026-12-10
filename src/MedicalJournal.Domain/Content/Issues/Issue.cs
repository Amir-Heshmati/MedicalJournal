namespace MedicalJournal.Domain.Content;

public sealed class Issue
{
    private Issue() { }

    public Issue(int number, string title)
    {
        if (number < 1)
            throw new ArgumentOutOfRangeException(nameof(number));

        Number = number;
        Title = title.Trim();
    }

    public int Id { get; private set; }
    public int Number { get; private set; }
    public string Title { get; private set; } = "";
    public DateTimeOffset? PublishedAt { get; private set; }
    public DateTimeOffset? ScheduledAt { get; private set; }
    public byte[]? Cover { get; private set; }
    public byte[]? Pdf { get; private set; }
    public byte[] Version { get; private set; } = [];

    public void SetFiles(byte[]? cover, byte[]? pdf)
    {
        if (PublishedAt.HasValue)
            throw new InvalidOperationException("فایل شماره منتشرشده قابل تغییر نیست.");

        if (cover is not null)
            Cover = cover;
        if (pdf is not null)
            Pdf = pdf;
    }

    public void MoveArticle(IReadOnlyCollection<Publication> contents, int articleId, bool earlier)
    {
        if (PublishedAt.HasValue)
            throw new InvalidOperationException("ترتیب شماره منتشرشده قابل تغییر نیست.");

        if (contents.Any(x => x.IssueId != Id))
            throw new InvalidOperationException("مطالب باید متعلق به همین شماره باشند.");

        var ordered = contents.OrderBy(x => x.IssuePosition ?? int.MaxValue).ThenBy(x => x.Id).ToList();
        var index = ordered.FindIndex(x => x.Id == articleId);
        if (index < 0)
            throw new KeyNotFoundException();

        var other = index + (earlier ? -1 : 1);
        if (other < 0 || other >= ordered.Count)
            return;

        (ordered[index], ordered[other]) = (ordered[other], ordered[index]);
        for (var position = 0; position < ordered.Count; position++)
            ordered[position].SetIssuePosition(position + 1);
    }

    public void SetSchedule(DateTimeOffset? at, IReadOnlyCollection<Publication> contents)
    {
        if (at.HasValue)
            EnsureReady(contents);
        else if (PublishedAt.HasValue)
            throw new InvalidOperationException("این شماره قبلا منتشر شده است.");

        ScheduledAt = at;
    }

    public void Publish(IReadOnlyCollection<Publication> contents, DateTimeOffset now)
    {
        EnsureReady(contents);
        foreach (var publication in contents)
            publication.Publish(now);

        PublishedAt = now;
        ScheduledAt = null;
    }

    private void EnsureReady(IReadOnlyCollection<Publication> contents)
    {
        if (PublishedAt.HasValue)
            throw new InvalidOperationException("این شماره قبلا منتشر شده است.");

        if (contents.Count == 0 || contents.Any(x => x.IssueId != Id || x.Status != PublicationStatus.Approved))
            throw new InvalidOperationException("شماره باید دست‌کم یک مطلب داشته باشد و تمام مطالب آن تأیید شده باشند.");
    }
}
