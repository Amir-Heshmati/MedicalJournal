using System.ComponentModel.DataAnnotations;
using MedicalJournal.Domain.Content;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Drafts;

public abstract class NewsPhotoForm
{
    public IFormFile? Photo { get; set; }

    [StringLength(6000, ErrorMessage = "منابع می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string? References { get; set; }

    [EnumDataType(typeof(NewsCategory), ErrorMessage = "دسته خبر معتبر نیست.")]
    public NewsCategory? Category { get; set; }

    [StringLength(PublicationPhoto.MaximumAltLength, ErrorMessage = "توضیح عکس می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string? PhotoAlt { get; set; }
}
