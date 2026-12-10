using System.ComponentModel.DataAnnotations;

namespace MedicalJournal.Web.ViewModels.Manuscripts;

public sealed class ResubmitForm
{
    [Required, StringLength(180)]
    public string Title { get; set; } = "";

    [Required, StringLength(400)]
    public string Summary { get; set; } = "";

    [Required, StringLength(40000)]
    public string Body { get; set; } = "";

    [StringLength(6000)]
    public string? References { get; set; }
}
