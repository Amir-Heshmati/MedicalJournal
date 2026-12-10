using System.ComponentModel.DataAnnotations;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Contacts;

public sealed class ContactReplyForm
{
    [Required(ErrorMessage = "متن پاسخ را وارد کنید."), StringLength(4000, ErrorMessage = "متن پاسخ می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Text { get; set; } = "";
}
