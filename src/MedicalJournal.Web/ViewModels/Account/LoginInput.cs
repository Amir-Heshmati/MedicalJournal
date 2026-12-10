using System.ComponentModel.DataAnnotations;

namespace MedicalJournal.Web.ViewModels.Account;

public sealed class LoginInput
{
    [Required(ErrorMessage = "نام کاربری را وارد کنید."), StringLength(256, ErrorMessage = "نام کاربری می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string UserName { get; set; } = "";

    [Required(ErrorMessage = "رمز عبور را وارد کنید."), DataType(DataType.Password), StringLength(256, ErrorMessage = "رمز عبور می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}
