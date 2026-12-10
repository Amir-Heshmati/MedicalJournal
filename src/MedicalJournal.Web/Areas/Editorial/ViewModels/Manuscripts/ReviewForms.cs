using System.ComponentModel.DataAnnotations;
using MedicalJournal.Domain.Content;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Manuscripts;

public sealed class AssignReviewForm
{
    [Required(ErrorMessage = "داور را انتخاب کنید."), StringLength(450, ErrorMessage = "داور می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Reviewer { get; set; } = "";

    [Required(ErrorMessage = "مهلت داوری را وارد کنید.")]
    public DateOnly? DueOn { get; set; }
}

public sealed class ReviewForm
{
    [EnumDataType(typeof(ReviewRecommendation), ErrorMessage = "پیشنهاد داور معتبر نیست.")]
    public ReviewRecommendation Recommendation { get; set; }

    [Required(ErrorMessage = "توضیح را وارد کنید."), StringLength(3000, ErrorMessage = "توضیح می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Note { get; set; } = "";
}
