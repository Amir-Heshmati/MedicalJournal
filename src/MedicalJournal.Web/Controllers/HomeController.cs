using MedicalJournal.Application.Publishing;
using MedicalJournal.Domain.Content;
using MedicalJournal.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Controllers;

public sealed class HomeController(IPublicationQueries queries) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
        => View(new FrontPage(await queries.BrowseAsync(PublicationKind.News, null, 8, ct),
            (await queries.IssuesAsync(ct)).FirstOrDefault()));

    public IActionResult Error() => Problem("خطایی در نمایش صفحه رخ داد.");
}

public record FrontPage(IReadOnlyList<PublicationItem> News, IssueItem? LatestIssue);
