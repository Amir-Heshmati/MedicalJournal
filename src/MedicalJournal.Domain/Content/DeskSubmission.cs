namespace MedicalJournal.Domain.Content;

public enum SubmissionStatus { Received, Assigned, Reviewed, Accepted, Rejected, RevisionRequested }
public enum ReviewRecommendation { Accept = 1, Revise = 2, Reject = 3 }

public sealed class DeskSubmission
{
    private DeskSubmission() { }

    public DeskSubmission(string name, string email, string title, string summary, string body, string? references, DateTimeOffset received)
    {
        Token = Guid.NewGuid();
        Name = name.Trim();
        Email = email.Trim();
        Title = title.Trim();
        Summary = summary.Trim();
        Body = body.Trim();
        References = references?.Trim();
        Received = received;
    }

    public int Id { get; private set; }
    public Guid Token { get; private set; }
    public string Name { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string Title { get; private set; } = "";
    public string Summary { get; private set; } = "";
    public string Body { get; private set; } = "";
    public string? References { get; private set; }
    public DateTimeOffset Received { get; private set; }
    public SubmissionStatus Status { get; private set; }
    public DateOnly? ReviewDueOn { get; private set; }
    public string? ReviewerId { get; private set; }
    public ReviewRecommendation? Recommendation { get; private set; }
    public string? ReviewNote { get; private set; }
    public int RoundNumber { get; private set; } = 1;
    public DateTimeOffset? ReviewedAt { get; private set; }
    public DateTimeOffset? DecisionAt { get; private set; }
    public string? DecisionNote { get; private set; }
    public byte[] Version { get; private set; } = [];

    public void Assign(string reviewerId, DateOnly dueOn)
    {
        if (Status is not (SubmissionStatus.Received or SubmissionStatus.Assigned))
            throw new InvalidOperationException("تغییر داور برای این وضعیت ممکن نیست.");

        ReviewerId = reviewerId;
        ReviewDueOn = dueOn;
        Status = SubmissionStatus.Assigned;
    }

    public void Review(string reviewerId, ReviewRecommendation recommendation, string note, DateTimeOffset at)
    {
        if (Status != SubmissionStatus.Assigned || ReviewerId != reviewerId)
            throw new InvalidOperationException("این داوری به حساب شما واگذار نشده است.");
        if (!Enum.IsDefined(recommendation) || string.IsNullOrWhiteSpace(note))
            throw new InvalidOperationException("نظر و پیشنهاد داوری را وارد کنید.");

        Recommendation = recommendation;
        ReviewNote = note.Trim();
        ReviewedAt = at;
        Status = SubmissionStatus.Reviewed;
    }

    public void RequestRevision(string note, DateTimeOffset at)
    {
        if (Status != SubmissionStatus.Reviewed || string.IsNullOrWhiteSpace(note))
            throw new InvalidOperationException("پس از داوری، توضیح اصلاح را وارد کنید.");

        DecisionNote = note.Trim();
        DecisionAt = at;
        Status = SubmissionStatus.RevisionRequested;
    }

    public SubmissionRound Resubmit(string title, string summary, string body, string? references, DateTimeOffset at)
    {
        if (Status != SubmissionStatus.RevisionRequested)
            throw new InvalidOperationException("در این وضعیت ارسال نسخه اصلاح‌شده امکان ندارد.");

        var previousRound = new SubmissionRound(this, at);
        RoundNumber++;
        Title = title.Trim();
        Summary = summary.Trim();
        Body = body.Trim();
        References = references?.Trim();
        ReviewNote = null;
        ReviewedAt = null;
        DecisionAt = null;
        Recommendation = null;
        DecisionNote = null;
        ReviewerId = null;
        ReviewDueOn = null;
        Status = SubmissionStatus.Received;
        return previousRound;
    }

    public void Decide(bool accept, string note, DateTimeOffset at)
    {
        if (Status != SubmissionStatus.Reviewed || string.IsNullOrWhiteSpace(note))
            throw new InvalidOperationException("پس از ثبت داوری، دلیل تصمیم را وارد کنید.");

        DecisionNote = note.Trim();
        DecisionAt = at;
        Status = accept ? SubmissionStatus.Accepted : SubmissionStatus.Rejected;
    }
}
