using MedicalJournal.Application.Publishing;
using MedicalJournal.Domain.Content;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Controllers;

public sealed class PublicationController(IPublicationQueries queries, IIssueFileQueries files, IPublicationPhotos photos) : Controller
{
    [HttpGet("/news")]
    public async Task<IActionResult> News(string? q, CancellationToken ct)
    {
        ViewData["Query"] = q;
        return View(await queries.BrowseAsync(PublicationKind.News, q, 100, ct));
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
}
