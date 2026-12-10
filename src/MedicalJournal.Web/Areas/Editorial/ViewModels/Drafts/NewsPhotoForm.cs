using System.ComponentModel.DataAnnotations;
using MedicalJournal.Domain.Content;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Drafts;

public abstract class NewsPhotoForm
{
    public IFormFile? Photo { get; set; }

    [StringLength(6000)]
    public string? References { get; set; }

    [EnumDataType(typeof(NewsCategory))]
    public NewsCategory? Category { get; set; }

    [StringLength(PublicationPhoto.MaximumAltLength)]
    public string? PhotoAlt { get; set; }
}
