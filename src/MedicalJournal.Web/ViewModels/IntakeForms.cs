using System.ComponentModel.DataAnnotations;
using MedicalJournal.Application.Publishing;
using MedicalJournal.Domain.Content;

namespace MedicalJournal.Web.ViewModels;

public abstract class VisitorForm
{
    [Required, StringLength(120)]
    public string Name { get; set; } = "";

    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = "";
}

public sealed class ContactForm : VisitorForm
{
    [Required, StringLength(180)]
    public string Subject { get; set; } = "";

    [Required, StringLength(4000)]
    public string Body { get; set; } = "";
}

public sealed class SubmissionForm : VisitorForm
{
    [Required, StringLength(180)]
    public string Title { get; set; } = "";

    [Required, StringLength(400)]
    public string Summary { get; set; } = "";

    [Required, StringLength(40000)]
    public string Body { get; set; } = "";

    [StringLength(6000)]
    public string? References { get; set; }
}

public sealed class AssignReviewForm
{
    [Required, StringLength(450)]
    public string Reviewer { get; set; } = "";

    [Required]
    public DateOnly? DueOn { get; set; }
}

public sealed class ReviewForm
{
    [EnumDataType(typeof(ReviewRecommendation))]
    public ReviewRecommendation Recommendation { get; set; }

    [Required, StringLength(3000)]
    public string Note { get; set; } = "";
}

public class DecisionNoteForm
{
    [Required, StringLength(3000)]
    public string Note { get; set; } = "";
}

public sealed class DecisionForm : DecisionNoteForm
{
    [Required]
    public bool? Accept { get; set; }

    public int? IssueId { get; set; }
}

public sealed class ResubmitForm
{
    [Required, StringLength(180)]
    public string Title { get; set; } = "";

    [Required, StringLength(400)]
    public string Summary { get; set; } = "";

    [Required, StringLength(40000)]
    public string Body { get; set; } = "";

    [StringLength(6000)]
    public string? References { get; set; }
}

public sealed record SubmissionReviewPage(DeskSubmission Submission, bool IsEditor,
    IReadOnlyList<AuthorAccount> Authors, IReadOnlyList<IssueItem> Issues, IReadOnlyList<SubmissionRoundHistory> History, DateOnly Today);
public sealed record IssueArticleSearchPage(string? Query, IReadOnlyList<IssueArticleSearchHit> Results);

public static class SubmissionLabels
{
    public static string Label(this SubmissionStatus status) => status switch
    {
        SubmissionStatus.Received => "دریافت‌شده",
        SubmissionStatus.Assigned => "در انتظار داوری",
        SubmissionStatus.Reviewed => "در انتظار تصمیم سردبیر",
        SubmissionStatus.Accepted => "پذیرفته‌شده",
        SubmissionStatus.Rejected => "ردشده",
        SubmissionStatus.RevisionRequested => "در انتظار نسخه اصلاح‌شده",
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };

    public static string Label(this ReviewRecommendation recommendation) => recommendation switch
    {
        ReviewRecommendation.Accept => "پذیرش",
        ReviewRecommendation.Revise => "نیاز به اصلاح",
        ReviewRecommendation.Reject => "رد",
        _ => throw new ArgumentOutOfRangeException(nameof(recommendation))
    };
}

public sealed class ContactReplyForm
{
    [Required, StringLength(4000)]
    public string Text { get; set; } = "";
}
