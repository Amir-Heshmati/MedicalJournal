using System.ComponentModel.DataAnnotations;

namespace MedicalJournal.Web.ViewModels.Account;

public sealed class LoginInput
{
    [Required, StringLength(256)]
    public string UserName { get; set; } = "";

    [Required, DataType(DataType.Password), StringLength(256)]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}
