using System.ComponentModel.DataAnnotations;
using MedicalJournal.Application.Accounts;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Authors;

public class EditAuthorForm
{
    [Required(ErrorMessage = "نام نمایشی را وارد کنید."), StringLength(120)]
    public string DisplayName { get; set; } = "";

    public bool Disabled { get; set; }
}

public sealed class CreateAuthorForm : EditAuthorForm
{
    [EnumDataType(typeof(EditorialAccountRole))]
    public EditorialAccountRole Role { get; set; }
    [Required(ErrorMessage = "نام کاربری را وارد کنید."), StringLength(80)]
    public string UserName { get; set; } = "";

    [Required(ErrorMessage = "رمز عبور را وارد کنید."), DataType(DataType.Password), StringLength(128)]
    public string Password { get; set; } = "";
}
