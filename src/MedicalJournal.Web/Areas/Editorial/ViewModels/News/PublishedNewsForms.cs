using System.ComponentModel.DataAnnotations;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.News;

public class NewsChangeForm
{
    [Required(ErrorMessage = "صفحه را دوباره باز کنید و فرم را بفرستید."), StringLength(40, ErrorMessage = "نسخه می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Version { get; set; } = "";

    [Required(ErrorMessage = "دلیل تغییر را وارد کنید."), StringLength(600, ErrorMessage = "دلیل تغییر می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Reason { get; set; } = "";
}

public sealed class CorrectNewsForm : NewsChangeForm
{
    [Required(ErrorMessage = "عنوان را وارد کنید."), StringLength(180, ErrorMessage = "عنوان می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "خلاصه را وارد کنید."), StringLength(400, ErrorMessage = "خلاصه می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Summary { get; set; } = "";

    [Required(ErrorMessage = "متن را وارد کنید."), StringLength(40000, ErrorMessage = "متن می‌تواند حداکثر {1} نویسه داشته باشد.")]
    public string Body { get; set; } = "";
}
