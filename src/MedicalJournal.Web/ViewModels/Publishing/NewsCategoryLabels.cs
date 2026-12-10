using MedicalJournal.Domain.Content;

namespace MedicalJournal.Web.ViewModels.Publishing;

public static class NewsCategoryLabels
{
    public static string Label(this NewsCategory category) => category switch
    {
        NewsCategory.Research => "پژوهش",
        NewsCategory.Education => "آموزش",
        NewsCategory.UniversityEvents => "رویدادهای دانشگاهی",
        NewsCategory.PublicHealth => "سلامت عمومی",
        _ => throw new ArgumentOutOfRangeException(nameof(category))
    };
}
