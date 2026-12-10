using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Drafts;

public sealed class EditForm : NewsPhotoForm
{
    public bool RemovePhoto { get; set; }

    [BindNever]
    public bool IsNews { get; set; }

    [BindNever]
    public string? ExistingPhotoAlt { get; set; }
    [Required, StringLength(180)]
    public string Title { get; set; } = "";

    [Required, StringLength(400)]
    public string Summary { get; set; } = "";

    [Required, StringLength(40000)]
    public string Body { get; set; } = "";
}
