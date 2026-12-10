using System.ComponentModel.DataAnnotations;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.News;

public class NewsChangeForm
{
    [Required, StringLength(40)]
    public string Version { get; set; } = "";

    [Required, StringLength(600)]
    public string Reason { get; set; } = "";
}

public sealed class CorrectNewsForm : NewsChangeForm
{
    [Required, StringLength(180)]
    public string Title { get; set; } = "";

    [Required, StringLength(400)]
    public string Summary { get; set; } = "";

    [Required, StringLength(40000)]
    public string Body { get; set; } = "";
}
