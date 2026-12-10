using System.ComponentModel.DataAnnotations;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Issues;

public sealed class IssueForm
{
    [Range(1, int.MaxValue, ErrorMessage = "شماره نشریه باید عددی بزرگ‌تر از صفر باشد.")]
    public int Number { get; set; }

    [Required(ErrorMessage = "عنوان شماره را وارد کنید."), StringLength(180, ErrorMessage = "عنوان می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Title { get; set; } = "";
}
