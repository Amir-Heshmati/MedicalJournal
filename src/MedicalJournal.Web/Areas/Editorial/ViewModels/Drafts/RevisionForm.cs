using System.ComponentModel.DataAnnotations;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Drafts;

public sealed class RevisionForm
{
    [Required(ErrorMessage = "توضیح را وارد کنید."), StringLength(1000, ErrorMessage = "توضیح می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Note { get; set; } = "";
}
