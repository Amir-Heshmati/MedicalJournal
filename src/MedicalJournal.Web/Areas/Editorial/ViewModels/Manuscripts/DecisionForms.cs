using System.ComponentModel.DataAnnotations;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Manuscripts;

public class DecisionNoteForm
{
    [Required, StringLength(3000)]
    public string Note { get; set; } = "";
}

public sealed class DecisionForm : DecisionNoteForm
{
    [Required]
    public bool? Accept { get; set; }

    public int? IssueId { get; set; }
}
