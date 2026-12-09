namespace MedicalJournal.Domain.Content;

public sealed class ContactMessage
{
    private ContactMessage() { }

    public ContactMessage(string name, string email, string subject, string body, DateTimeOffset received)
    {
        Name = name.Trim();
        Email = email.Trim();
        Subject = subject.Trim();
        Body = body.Trim();
        Received = received;
        TrackingToken = Guid.NewGuid();
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string Subject { get; private set; } = "";
    public string Body { get; private set; } = "";
    public DateTimeOffset Received { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }

    public Guid? TrackingToken { get; private set; }
    public string? ReplyText { get; private set; }
    public DateTimeOffset? RepliedAt { get; private set; }
    public byte[] Version { get; private set; } = [];

    public void MarkRead(DateTimeOffset at) => ReadAt ??= at;

    public void Reply(string text, DateTimeOffset at)
    {
        if (TrackingToken is null)
            throw new InvalidOperationException("برای این پیام نشانی پیگیری صادر نشده است.");

        if (RepliedAt.HasValue)
            throw new InvalidOperationException("برای این پیام قبلا پاسخ ثبت شده است.");

        ReplyText = text.Trim();
        RepliedAt = at;
        MarkRead(at);
    }
}
