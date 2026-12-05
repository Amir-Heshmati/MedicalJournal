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

    public void Publish(IReadOnlyCollection<Publication> contents, DateTimeOffset now)
    {
        if (PublishedAt.HasValue)
            throw new InvalidOperationException("این شماره قبلا منتشر شده است.");

        if (contents.Count == 0 || contents.Any(x => x.IssueId != Id || x.Status != PublicationStatus.Approved))
            throw new InvalidOperationException("شماره باید دست‌کم یک مطلب داشته باشد و تمام مطالب آن تایید شده باشند.");

        foreach (var publication in contents)
            publication.Publish(now);

        PublishedAt = now;
    }
}
