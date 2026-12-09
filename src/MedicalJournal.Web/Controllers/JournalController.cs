using MedicalJournal.Application.Publishing;
using MedicalJournal.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Controllers;

public sealed class JournalController(IJournalIntake intake, IPublicationQueries publications) : Controller
{
    [HttpGet("/about")]
    public IActionResult About() => View();

    [HttpGet("/contribute")]
    public IActionResult Contribute() => View();

    [HttpGet("/contact")]
    public IActionResult Contact() => View(new ContactForm());

    [HttpPost("/contact"), RequestSizeLimit(64 * 1024)]
    public async Task<IActionResult> Contact(ContactForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(form);

        var token = await intake.ContactAsync(form.Name, form.Email, form.Subject, form.Body, ct);
        return RedirectToAction(nameof(TrackContact), new { token });
    }

    [HttpGet("/contact/track/{token:guid}"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> TrackContact(Guid token, CancellationToken ct)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        var result = await intake.TrackContactAsync(token, ct);
        return result is null ? NotFound() : View(result);
    }

    [HttpGet("/submit")]
    public IActionResult Submit() => View(new SubmissionForm());

    [HttpPost("/submit"), RequestSizeLimit(512 * 1024)]
    public async Task<IActionResult> Submit(SubmissionForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(form);

        var token = await intake.SubmitAsync(form.Name, form.Email, form.Title, form.Summary, form.Body, form.References, ct);
        return RedirectToAction(nameof(Track), new { token });
    }

    [HttpGet("/submission/{token:guid}"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Track(Guid token, CancellationToken ct)
    {
        var result = await intake.TrackAsync(token, ct);
        ViewData["Token"] = token;
        return result is null ? NotFound() : View(result);
    }

    [HttpPost("/submission/{token:guid}/revise"), RequestSizeLimit(512 * 1024)]
    public async Task<IActionResult> Resubmit(Guid token, ResubmitForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest("فرم اصلاح را کامل کنید.");

        try { await intake.ResubmitAsync(token, form.Title, form.Summary, form.Body, form.References, ct); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { TempData["IntakeNotice"] = ex.Message; }
        return RedirectToAction(nameof(Track), new { token });
    }

    [HttpGet("/article-search")]
    public async Task<IActionResult> ArticleSearch(string? q, CancellationToken ct)
    {
        var query = q?.Trim();
        if (query?.Length > 160)
            return BadRequest();

        var results = string.IsNullOrEmpty(query) ? [] : await publications.SearchIssueArticlesAsync(query, ct);
        return View(new IssueArticleSearchPage(query, results));
    }
}
