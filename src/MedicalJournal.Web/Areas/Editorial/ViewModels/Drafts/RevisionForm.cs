using System.ComponentModel.DataAnnotations;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Drafts;

public sealed class RevisionForm
{
    [Required, StringLength(1000)]
    public string Note { get; set; } = "";
}
