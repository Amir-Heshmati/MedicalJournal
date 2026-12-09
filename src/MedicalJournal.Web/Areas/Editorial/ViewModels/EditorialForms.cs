using System.ComponentModel.DataAnnotations;
using MedicalJournal.Application.Publishing;
using MedicalJournal.Domain.Content;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels;

public abstract class NewsPhotoForm
{
    public IFormFile? Photo { get; set; }

    [StringLength(6000)]
    public string? References { get; set; }

    [EnumDataType(typeof(NewsCategory))]
    public NewsCategory? Category { get; set; }

    [StringLength(PublicationPhoto.MaximumAltLength)]
    public string? PhotoAlt { get; set; }
}

public sealed class DraftForm : NewsPhotoForm, IValidatableObject
{
    [Required(ErrorMessage = "عنوان را وارد کنید."), StringLength(180)]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "خلاصه را وارد کنید."), StringLength(400)]
    public string Summary { get; set; } = "";

    [Required(ErrorMessage = "متن را وارد کنید."), StringLength(40000)]
    public string Body { get; set; } = "";

    [EnumDataType(typeof(PublicationKind))]
    public PublicationKind Kind { get; set; }

    public int? IssueId { get; set; }

    [BindNever]
    public IReadOnlyList<IssueItem> Issues { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Kind == PublicationKind.Article && Category is not null)
            yield return new ValidationResult("دسته فقط برای خبر قابل انتخاب است.", [nameof(Category)]);

        if (Kind == PublicationKind.Article && (Photo is not null || !string.IsNullOrWhiteSpace(PhotoAlt)))
            yield return new ValidationResult("عکس اختصاصی در این فرم فقط برای خبر است.", [nameof(Photo)]);

        if (Photo is null && !string.IsNullOrWhiteSpace(PhotoAlt))
            yield return new ValidationResult("برای توضیح عکس، ابتدا یک فایل انتخاب کنید.", [nameof(Photo)]);

        if ((Kind == PublicationKind.Article) != IssueId.HasValue)
            yield return new ValidationResult("برای مطلب نشریه یک شماره انتخاب کنید و برای خبر انتخاب شماره را خالی بگذارید.", [nameof(IssueId)]);
    }
}

public sealed class IssueForm
{
    [Range(1, int.MaxValue)]
    public int Number { get; set; }

    [Required(ErrorMessage = "عنوان شماره را وارد کنید."), StringLength(180)]
    public string Title { get; set; } = "";
}

public sealed class EditForm : NewsPhotoForm
{
    public bool RemovePhoto { get; set; }

    [BindNever]
    public bool IsNews { get; set; }

    [BindNever]
    public string? ExistingPhotoAlt { get; set; }
    [Required, StringLength(180)]
    public string Title { get; set; } = "";

    [Required, StringLength(400)]
    public string Summary { get; set; } = "";

    [Required, StringLength(40000)]
    public string Body { get; set; } = "";
}

public sealed class RevisionForm
{
    [Required, StringLength(1000)]
    public string Note { get; set; } = "";
}

public sealed record DeskPage(QueuePage<EditorialItem> Results, IReadOnlyList<IssueItem> Issues,
    string UserId, bool IsEditor, DeskFilter Filter, IReadOnlyList<QueuePerson> Authors);

public sealed record SubmissionQueuePage(QueuePage<SubmissionRow> Results, SubmissionFilter Filter,
    bool IsEditor, IReadOnlyList<AuthorAccount> Reviewers, DateOnly Today);
