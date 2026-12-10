using System.ComponentModel.DataAnnotations;
using MedicalJournal.Application.Publishing.Reading;
using MedicalJournal.Domain.Content;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Drafts;

public sealed class DraftForm : NewsPhotoForm, IValidatableObject
{
    [Required(ErrorMessage = "عنوان را وارد کنید."), StringLength(180, ErrorMessage = "عنوان می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "خلاصه را وارد کنید."), StringLength(400, ErrorMessage = "خلاصه می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Summary { get; set; } = "";

    [Required(ErrorMessage = "متن را وارد کنید."), StringLength(40000, ErrorMessage = "متن می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Body { get; set; } = "";

    [EnumDataType(typeof(PublicationKind), ErrorMessage = "نوع محتوا معتبر نیست.")]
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
