using System.Security.Claims;
using MedicalJournal.Application.Publishing;
using MedicalJournal.Web.Areas.Editorial.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Areas.Editorial.Controllers;

[Area("Editorial")]
[Authorize(Roles = "Author,Editor")]
public sealed class DeskController(IEditorialWorkflow workflow) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsEditor => User.IsInRole("Editor");

    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(new DeskPage(await workflow.DraftsAsync(UserId, IsEditor, ct),
            await workflow.OpenIssuesAsync(ct), UserId, IsEditor));

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct)
        => View(new DraftForm { Issues = await workflow.OpenIssuesAsync(ct) });

    [HttpPost]
    public async Task<IActionResult> Create(DraftForm form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await workflow.CreateDraftAsync(new(form.Title, form.Summary, form.Body, form.Kind, form.IssueId), UserId, ct);
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
        }

        form.Issues = await workflow.OpenIssuesAsync(ct);
        return View(form);
    }

    [HttpPost]
    public Task<IActionResult> Change(int id, EditorialAction? transition, CancellationToken ct)
        => transition is { } action ? ApplyAsync(() => workflow.ChangeAsync(id, action, UserId, IsEditor, ct)) : Task.FromResult<IActionResult>(BadRequest());

    [Authorize(Roles = "Editor"), HttpGet]
    public IActionResult CreateIssue() => View(new IssueForm());

    [Authorize(Roles = "Editor"), HttpPost]
    public async Task<IActionResult> CreateIssue(IssueForm form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await workflow.CreateIssueAsync(form.Number, form.Title, ct);
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
        }

        return View(form);
    }

    [Authorize(Roles = "Editor"), HttpPost]
    public Task<IActionResult> PublishIssue(int id, CancellationToken ct)
        => ApplyAsync(() => workflow.PublishIssueAsync(id, ct));

    private async Task<IActionResult> ApplyAsync(Func<Task> operation)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        try
        {
            await operation();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            TempData["Notice"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}
