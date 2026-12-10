using System.ComponentModel.DataAnnotations;
using MedicalJournal.Domain.Content;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Manuscripts;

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
