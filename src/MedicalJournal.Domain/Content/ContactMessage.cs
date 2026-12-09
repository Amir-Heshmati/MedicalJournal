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
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string Subject { get; private set; } = "";
    public string Body { get; private set; } = "";
    public DateTimeOffset Received { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }

    public void MarkRead(DateTimeOffset at) => ReadAt ??= at;
}
