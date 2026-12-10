using System.ComponentModel.DataAnnotations;
using MedicalJournal.Web.ViewModels.Shared;

namespace MedicalJournal.Web.ViewModels.Contacts;

public sealed class ContactForm : VisitorForm
{
    [Required, StringLength(180)]
    public string Subject { get; set; } = "";

    [Required, StringLength(4000)]
    public string Body { get; set; } = "";
}
