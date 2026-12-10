using System.ComponentModel.DataAnnotations;

namespace MedicalJournal.Web.ViewModels.Shared;

public abstract class VisitorForm
{
    [Required(ErrorMessage = "نام را وارد کنید."), StringLength(120, ErrorMessage = "نام می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "ایمیل را وارد کنید."), EmailAddress(ErrorMessage = "یک نشانی ایمیل معتبر وارد کنید."), StringLength(254, ErrorMessage = "ایمیل می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Email { get; set; } = "";
}
