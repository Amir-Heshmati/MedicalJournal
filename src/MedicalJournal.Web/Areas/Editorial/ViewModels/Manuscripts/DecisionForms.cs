using System.ComponentModel.DataAnnotations;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Manuscripts;

public class DecisionNoteForm
{
    [Required(ErrorMessage = "توضیح را وارد کنید."), StringLength(3000, ErrorMessage = "توضیح می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Note { get; set; } = "";
}

public sealed class DecisionForm : DecisionNoteForm
{
    [Required(ErrorMessage = "پذیرش یا رد مقاله را مشخص کنید.")]
    public bool? Accept { get; set; }

    public int? IssueId { get; set; }
}
