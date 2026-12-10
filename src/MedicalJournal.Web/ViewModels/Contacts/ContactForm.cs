using System.ComponentModel.DataAnnotations;
using MedicalJournal.Web.ViewModels.Shared;

namespace MedicalJournal.Web.ViewModels.Contacts;

public sealed class ContactForm : VisitorForm
{
    [Required(ErrorMessage = "موضوع پیام را وارد کنید."), StringLength(180, ErrorMessage = "موضوع پیام می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Subject { get; set; } = "";

    [Required(ErrorMessage = "متن را وارد کنید."), StringLength(4000, ErrorMessage = "متن می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Body { get; set; } = "";
}
