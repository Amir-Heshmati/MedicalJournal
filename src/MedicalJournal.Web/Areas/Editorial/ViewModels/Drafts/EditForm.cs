using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Drafts;

public sealed class EditForm : NewsPhotoForm
{
    public bool RemovePhoto { get; set; }

    [BindNever]
    public bool IsNews { get; set; }

    [BindNever]
    public string? ExistingPhotoAlt { get; set; }
    [Required(ErrorMessage = "عنوان را وارد کنید."), StringLength(180, ErrorMessage = "عنوان می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "خلاصه را وارد کنید."), StringLength(400, ErrorMessage = "خلاصه می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Summary { get; set; } = "";

    [Required(ErrorMessage = "متن را وارد کنید."), StringLength(40000, ErrorMessage = "متن می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Body { get; set; } = "";
}
