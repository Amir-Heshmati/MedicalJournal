using System.ComponentModel.DataAnnotations;

namespace MedicalJournal.Web.ViewModels.Shared;

public abstract class VisitorForm
{
    [Required, StringLength(120)]
    public string Name { get; set; } = "";

    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = "";
}
