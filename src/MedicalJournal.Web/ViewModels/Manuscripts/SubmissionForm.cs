using System.ComponentModel.DataAnnotations;
using MedicalJournal.Web.ViewModels.Shared;

namespace MedicalJournal.Web.ViewModels.Manuscripts;

public sealed class SubmissionForm : VisitorForm
{
    [Required(ErrorMessage = "عنوان را وارد کنید."), StringLength(180, ErrorMessage = "عنوان می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "خلاصه را وارد کنید."), StringLength(400, ErrorMessage = "خلاصه می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Summary { get; set; } = "";

    [Required(ErrorMessage = "متن را وارد کنید."), StringLength(40000, ErrorMessage = "متن می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Body { get; set; } = "";

    [StringLength(6000, ErrorMessage = "منابع می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string? References { get; set; }
}
