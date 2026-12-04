using MedicalJournal.Application.Publishing;
using MedicalJournal.Domain.Content;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Controllers;

public sealed class PublicationController(IPublicationQueries queries) : Controller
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

    [HttpGet("/issues")]
    public async Task<IActionResult> Issues(CancellationToken ct) => View(await queries.IssuesAsync(ct));

    [HttpGet("/issues/{id:int}")]
    public async Task<IActionResult> Issue(int id, CancellationToken ct)
        => await queries.IssueAsync(id, ct) is { } issue ? View(issue) : NotFound();
}
