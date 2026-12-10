using System.Data;
using MedicalJournal.Domain.Content;
using MedicalJournal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MedicalJournal.Web.Initialization;

internal static class PresentationSetup
{
    internal const string DatabaseName = "MedicalJournal_Presentation";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, string webRoot)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<JournalDbContext>();
        var userName = config["Setup:Author:User"]
            ?? throw new InvalidOperationException("Set up the presentation author before adding sample content.");
        var author = await provider.GetRequiredService<UserManager<IdentityUser>>().FindByNameAsync(userName)
            ?? throw new InvalidOperationException("The presentation author account was not created.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var first = await db.Issues.SingleOrDefaultAsync(x => x.Number == 1);
        if (first is not null)
        {
            if (first.Title != "از پرسش تا پژوهش" || first.PublishedAt is null)
                throw new InvalidOperationException("Issue 1 is already in use in the presentation database.");
            return;
        }

        var now = provider.GetRequiredService<TimeProvider>().GetUtcNow();
        var issue = new Issue(1, "از پرسش تا پژوهش");
        var nextIssue = new Issue(2, "پرونده گزارش دانشجویی");
        db.Issues.AddRange(issue, nextIssue);
        await db.SaveChangesAsync();

        var contents = new[]
        {
            Article("از یک پرسش تا گزارش", "مراحل شکل گرفتن یک گزارش پژوهشی دانشجویی.", issue.Id, author.Id),
            Article("گفت‌وگو در آزمایشگاه", "نمونه‌ای از آماده‌سازی یک مصاحبه برای نشریه.", issue.Id, author.Id)
        };
        foreach (var article in contents)
        {
            article.Submit();
            article.Approve();
        }
        issue.Publish(contents, now.AddDays(-1));
        db.Publications.AddRange(contents);
        db.Publications.AddRange(
            Article("پرسش‌های مصاحبه", "یک مطلب قابل بررسی برای شماره دوم.", nextIssue.Id, author.Id),
            Article("چیدن مطالب شماره", "یک مطلب دیگر برای نمایش تغییر ترتیب در شماره دوم.", nextIssue.Id, author.Id));

        var stories = new (string Title, string Summary, NewsCategory Category)[]
        {
            ("از آزمایشگاه تا صفحه خبر", "نمونه‌ای از روایت یک پرسش پژوهشی برای مخاطب عمومی.", NewsCategory.Research),
            ("پشت صحنه انتخاب جلد", "نقش عنوان و جلد در معرفی موضوع شماره.", NewsCategory.Education),
            ("مرور یک گزارش دانشجویی", "تمرینی برای بازبینی تیتر و خلاصه گزارش.", NewsCategory.Education),
            ("برنامه یک گفت‌وگوی دانشگاهی", "نمونه‌ای برای تمرین تنظیم خبر رویداد دانشگاهی.", NewsCategory.UniversityEvents),
            ("نقشه یک پرونده پژوهشی", "شیوه چیدن مطالب مرتبط در پرونده موضوعی.", NewsCategory.Research),
            ("چطور خبر سلامت را بخوانیم؟", "یادداشتی درباره تشخیص نویسنده، تاریخ و منبع یک خبر.", NewsCategory.PublicHealth),
            ("از پیش‌نویس تا انتشار", "معرفی مسیر بازبینی خبر در پنل نشریه.", NewsCategory.Education)
        };
        for (var index = 0; index < stories.Length; index++)
        {
            var story = stories[index];
            var news = News(story.Title, story.Summary, story.Category, author.Id);
            if (index == 0)
            {
                var bytes = await File.ReadAllBytesAsync(Path.Combine(webRoot, "media", "medical-research.jpg"));
                news.EditPhoto(new PublicationPhoto(bytes, "image/jpeg",
                    "دو پژوهشگر پزشکی در حال بررسی نمودار در آزمایشگاه"), null, false);
            }
            news.Submit();
            news.Approve();
            news.Publish(now.AddMinutes(-index));
            db.Publications.Add(news);
        }

        db.Publications.Add(News("خبر تمرینی آماده بازبینی",
            "با حساب نویسنده این پیش‌نویس را برای سردبیر بفرستید.", NewsCategory.UniversityEvents, author.Id));
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static Publication Article(string title, string summary, int issueId, string authorId)
        => new(title, summary, Body(summary), PublicationKind.Article, authorId, issueId);

    private static Publication News(string title, string summary, NewsCategory category, string authorId)
    {
        var story = new Publication(title, summary, Body(summary), PublicationKind.News, authorId, null);
        story.Categorize(category);
        return story;
    }

    private static string Body(string summary) => $"محتوای نمونه برای ارائه دانشگاهی.\n\n{summary}";
}
