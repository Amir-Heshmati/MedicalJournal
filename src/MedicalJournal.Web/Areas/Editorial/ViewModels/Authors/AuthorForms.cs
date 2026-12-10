using System.ComponentModel.DataAnnotations;
using MedicalJournal.Application.Accounts;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Authors;

public class EditAuthorForm
{
    [Required(ErrorMessage = "نام نمایشی را وارد کنید."), StringLength(120, ErrorMessage = "نام نمایشی می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string DisplayName { get; set; } = "";

    public bool Disabled { get; set; }
}

public sealed class CreateAuthorForm : EditAuthorForm
{
    [EnumDataType(typeof(EditorialAccountRole), ErrorMessage = "نقش حساب معتبر نیست.")]
    public EditorialAccountRole Role { get; set; }
    [Required(ErrorMessage = "نام کاربری را وارد کنید."), StringLength(80, ErrorMessage = "نام کاربری می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string UserName { get; set; } = "";

    [Required(ErrorMessage = "رمز عبور را وارد کنید."), DataType(DataType.Password), StringLength(128, ErrorMessage = "رمز عبور می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Password { get; set; } = "";
}
