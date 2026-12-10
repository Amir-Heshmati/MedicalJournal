using System.ComponentModel.DataAnnotations;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Issues;

public sealed class IssueForm
{
    [Range(1, int.MaxValue)]
    public int Number { get; set; }

    [Required(ErrorMessage = "عنوان شماره را وارد کنید."), StringLength(180)]
    public string Title { get; set; } = "";
}
