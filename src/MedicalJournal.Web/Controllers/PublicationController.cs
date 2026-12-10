using MedicalJournal.Application.Publishing.Issues;
using MedicalJournal.Application.Publishing.Reading;
using MedicalJournal.Domain.Content;
using MedicalJournal.Web.ViewModels.Publishing;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Controllers;

public sealed class PublicationController(IPublicationQueries queries, IIssueFileQueries files, IPublicationPhotos photos) : Controller
{
    [HttpGet("/news")]
    public async Task<IActionResult> News(string? q, NewsCategory? category, int? p, CancellationToken ct)
    {
        if (!ModelState.IsValid || category is { } selected && !Enum.IsDefined(selected))
            return BadRequest("فیلتر یا شماره صفحه معتبر نیست.");

        var search = q?.Trim();
        if (search?.Length > 160)
            return BadRequest("عبارت جستجو نباید بیشتر از ۱۶۰ نویسه باشد.");

        var results = await queries.BrowseNewsAsync(search, category, p ?? 1, ct);
        return View(new NewsArchivePage(results, search, category));
    }

    [HttpGet("/read/{id:int}")]
    public async Task<IActionResult> Read(int id, CancellationToken ct)
        => await queries.FindAsync(id, ct) is { } item ? View(item) : NotFound();

    [HttpGet("/read/{id:int}/photo")]
    public async Task<IActionResult> Photo(int id, CancellationToken ct)
        => await photos.FindPublishedAsync(id, ct) is { } photo
            ? File(photo.Bytes, photo.ContentType) : NotFound();

    [HttpGet("/issues")]
    public async Task<IActionResult> Issues(CancellationToken ct) => View(await queries.IssuesAsync(ct));

    [HttpGet("/issues/{id:int}/cover")]
    public async Task<IActionResult> Cover(int id, CancellationToken ct)
        => await files.CoverAsync(id, ct) is { } bytes ? File(bytes, "image/jpeg") : NotFound();

    [HttpGet("/issues/{id:int}/pdf")]
    public async Task<IActionResult> Pdf(int id, CancellationToken ct)
        => await files.PdfAsync(id, ct) is { } bytes ? File(bytes, "application/pdf", $"issue-{id}.pdf") : NotFound();

    [HttpGet("/issues/{id:int}")]
    public async Task<IActionResult> Issue(int id, CancellationToken ct)
        => await queries.IssueAsync(id, ct) is { } issue ? View(issue) : NotFound();

    [HttpGet("/article-search")]
    public async Task<IActionResult> ArticleSearch(string? q, CancellationToken ct)
    {
        var query = q?.Trim();
        if (query?.Length > 160)
            return BadRequest();

        var results = string.IsNullOrEmpty(query) ? [] : await queries.SearchIssueArticlesAsync(query, ct);
        return View(new IssueArticleSearchPage(query, results));
    }
}
