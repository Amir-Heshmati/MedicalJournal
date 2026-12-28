using MedicalJournal.Application.Publishing.Editorial;
using MedicalJournal.Web.Areas.Editorial.Controllers.Workflow;
using MedicalJournal.Web.Areas.Editorial.ViewModels.Issues;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Areas.Editorial.Controllers.Publishing;

[Area("Editorial")]
[Authorize(Roles = "Editor")]
[Route("Editorial/Desk/[action]/{id?}")]
public sealed class IssuesController(IEditorialWorkflow workflow) : EditorialChangeController
{
    [HttpGet("/Editorial/Issues")]
    public async Task<IActionResult> Open(CancellationToken ct)
        => View(await workflow.OpenIssuesAsync(ct));

    [HttpGet]
    public IActionResult Files(int id)
    {
        ViewData["IssueId"] = id;
        return View(new IssueFilesForm());
    }

    [HttpPost, RequestSizeLimit(13 * 1024 * 1024)]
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

    [HttpGet]
    public IActionResult CreateIssue() => View(new IssueForm());

    [HttpPost]
    public async Task<IActionResult> CreateIssue(IssueForm form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await workflow.CreateIssueAsync(form.Number, form.Title, ct);
                return RedirectToAction(nameof(Open));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
        }

        return View(form);
    }

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> PreviewIssue(int id, CancellationToken ct)
    {
        try { return View(await workflow.PreviewIssueAsync(id, ct)); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost]
    public async Task<IActionResult> MoveIssueArticle(int id, int articleId, bool? earlier, CancellationToken ct)
    {
        if (!ModelState.IsValid || earlier is null)
            return BadRequest();

        try { await workflow.MoveIssueArticleAsync(id, articleId, earlier.Value, ct); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { TempData["Notice"] = ex.Message; }

        return RedirectToAction(nameof(PreviewIssue), new { id });
    }

    [HttpPost]
    public Task<IActionResult> PublishIssue(int id, CancellationToken ct)
        => ApplyAsync(() => workflow.PublishIssueAsync(id, ct));
}
