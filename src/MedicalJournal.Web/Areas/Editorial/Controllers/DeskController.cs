using System.Security.Claims;
using MedicalJournal.Application.Publishing;
using MedicalJournal.Web.Areas.Editorial.ViewModels;
using MedicalJournal.Web.ViewModels;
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

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        try
        {
            var draft = await workflow.DraftAsync(id, UserId, ct);
            ViewData["DraftId"] = id;
            return View(new EditForm { Title = draft.Title, Summary = draft.Summary, Body = draft.Body });
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, EditForm form, CancellationToken ct)
    {
        if (ModelState.IsValid)
            return await ApplyAsync(() => workflow.EditDraftAsync(id, UserId, new(form.Title, form.Summary, form.Body), ct));

        ViewData["DraftId"] = id;
        return View(form);
    }

    [Authorize(Roles = "Editor"), HttpPost]
    public Task<IActionResult> RequestRevision(int id, RevisionForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            TempData["Notice"] = "دلیل اصلاح را وارد کنید. حداکثر طول ۱۰۰۰ نویسه است.";
            return Task.FromResult<IActionResult>(RedirectToAction(nameof(Index)));
        }

        return ApplyAsync(() => workflow.RequestRevisionAsync(id, form.Note, ct));
    }

    [Authorize(Roles = "Editor"), HttpGet]
    public IActionResult Files(int id)
    {
        ViewData["IssueId"] = id;
        return View(new IssueFilesForm());
    }

    [Authorize(Roles = "Editor"), HttpPost, RequestSizeLimit(13 * 1024 * 1024)]
    public async Task<IActionResult> Files(int id, IssueFilesForm form, CancellationToken ct)
    {
        var cover = await ReadFileAsync(form.Cover, 2 * 1024 * 1024, [0xff, 0xd8, 0xff], "جلد JPEG", ct);
        var pdf = await ReadFileAsync(form.Pdf, 10 * 1024 * 1024, "%PDF-"u8.ToArray(), "نسخه PDF", ct);
        if (form.Cover is null && form.Pdf is null)
            ModelState.AddModelError("", "دست‌کم یک فایل انتخاب کنید.");

        if (ModelState.IsValid)
            return await ApplyAsync(() => workflow.SetIssueFilesAsync(id, cover, pdf, ct));

        ViewData["IssueId"] = id;
        return View(form);
    }

    private async Task<byte[]?> ReadFileAsync(IFormFile? file, int maximum, byte[] signature, string label, CancellationToken ct)
    {
        if (file is null)
            return null;

        if (file.Length >= signature.Length && file.Length <= maximum)
        {
            await using var stream = file.OpenReadStream();
            var bytes = new byte[(int)file.Length];
            await stream.ReadExactlyAsync(bytes, ct);
            if (bytes.AsSpan().StartsWith(signature))
                return bytes;
        }

        ModelState.AddModelError("", $"نوع یا اندازه فایل {label} معتبر نیست.");
        return null;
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
