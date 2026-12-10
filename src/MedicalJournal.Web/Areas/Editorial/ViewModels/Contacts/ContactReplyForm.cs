using System.ComponentModel.DataAnnotations;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Contacts;

public sealed class ContactReplyForm
{
    [Required, StringLength(4000)]
    public string Text { get; set; } = "";
}
