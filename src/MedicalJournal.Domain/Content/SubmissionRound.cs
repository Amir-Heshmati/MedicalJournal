namespace MedicalJournal.Domain.Content;

public sealed class SubmissionRound
{
    private SubmissionRound() { }

    internal SubmissionRound(DeskSubmission item, DateTimeOffset closedAt)
    {
        SubmissionId = item.Id;
        Number = item.RoundNumber;
        Title = item.Title;
        Summary = item.Summary;
        Body = item.Body;
        References = item.References;
        ReviewerId = item.ReviewerId;
        ReviewDueOn = item.ReviewDueOn;
        Recommendation = item.Recommendation;
        ReviewNote = item.ReviewNote;
        ReviewedAt = item.ReviewedAt;
        DecisionNote = item.DecisionNote;
        DecisionAt = item.DecisionAt;
        ClosedAt = closedAt;
    }

    public int SubmissionId { get; private set; }
    public int Number { get; private set; }
    public string Title { get; private set; } = "";
    public string Summary { get; private set; } = "";
    public string Body { get; private set; } = "";
    public string? References { get; private set; }
    public DateOnly? ReviewDueOn { get; private set; }
    public string? ReviewerId { get; private set; }
    public ReviewRecommendation? Recommendation { get; private set; }
    public string? ReviewNote { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public string? DecisionNote { get; private set; }
    public DateTimeOffset? DecisionAt { get; private set; }
    public DateTimeOffset ClosedAt { get; private set; }
}
