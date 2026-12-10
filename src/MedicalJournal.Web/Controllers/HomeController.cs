using MedicalJournal.Application.Publishing.Reading;
using MedicalJournal.Web.ViewModels.Publishing;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Controllers;

public sealed class HomeController(IPublicationQueries queries) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
        => View(new FrontPage(await queries.LatestNewsAsync(8, ct),
            (await queries.IssuesAsync(ct)).FirstOrDefault()));

    public IActionResult Error() => Problem("خطایی در نمایش صفحه رخ داد.");
}
