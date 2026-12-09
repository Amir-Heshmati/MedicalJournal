using System.Security.Claims;
using MedicalJournal.Application.Publishing;
using MedicalJournal.Domain.Content;
using MedicalJournal.Web.Areas.Editorial.ViewModels;
using MedicalJournal.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Areas.Editorial.Controllers;

[Area("Editorial")]
[Authorize(Roles = "Author,Editor")]
public sealed class DeskController(IEditorialWorkflow workflow, IPublicationPhotos photos) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsEditor => User.IsInRole("Editor");

    [HttpGet]
    public async Task<IActionResult> Index(PublicationStatus? status, CancellationToken ct)
    {
        if (!ModelState.IsValid || status is { } selected && !Enum.IsDefined(selected))
            return BadRequest();

        return View(new DeskPage(await workflow.DraftsAsync(UserId, IsEditor, ct, status),
            await workflow.OpenIssuesAsync(ct), UserId, IsEditor, status));
    }

    [Authorize(Roles = "Editor"), HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ManageNews(int id, CancellationToken ct)
    {
        try { return View(await workflow.PublishedNewsAsync(id, ct)); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [Authorize(Roles = "Editor"), HttpPost]
    public Task<IActionResult> CorrectNews(int id, CorrectNewsForm form, CancellationToken ct)
        => ChangePublishedNewsAsync(id, () => workflow.CorrectNewsAsync(id, form.Version, form.Title,
            form.Summary, form.Body, form.Reason, UserId, ct), "اصلاح خبر ثبت شد.");

    [Authorize(Roles = "Editor"), HttpPost]
    public Task<IActionResult> WithdrawNews(int id, NewsChangeForm form, CancellationToken ct)
        => ChangePublishedNewsAsync(id, () => workflow.WithdrawNewsAsync(id, form.Version,
            form.Reason, UserId, ct), "خبر از انتشار خارج شد.");

    private async Task<IActionResult> ChangePublishedNewsAsync(int id, Func<Task> change, string success)
    {
        if (!ModelState.IsValid)
            return BadRequest("فیلدهای فرم و دلیل تغییر را بررسی کنید.");

        try
        {
            await change();
            TempData["Notice"] = success;
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { TempData["Notice"] = ex.Message; }

        return RedirectToAction(nameof(ManageNews), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct)
        => View(new DraftForm { Issues = await workflow.OpenIssuesAsync(ct) });

    [HttpPost, RequestSizeLimit(4 * 1024 * 1024)]
    public async Task<IActionResult> Create(DraftForm form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var photo = await ReadPhotoAsync(form, ct);
                if (ModelState.IsValid)
                {
                    await workflow.CreateDraftAsync(new(form.Title, form.Summary, form.Body, form.Kind, form.IssueId, photo, form.Category, form.References), UserId, ct);
                    return RedirectToAction(nameof(Index));
                }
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
            return View(new EditForm
            {
                Title = draft.Title, Summary = draft.Summary, Body = draft.Body,
                IsNews = draft.Kind == PublicationKind.News, PhotoAlt = draft.PhotoAlt,
                ExistingPhotoAlt = draft.PhotoAlt, Category = draft.Category, References = draft.References
            });
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost, RequestSizeLimit(4 * 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, EditForm form, CancellationToken ct)
    {
        try
        {
            var draft = await workflow.DraftAsync(id, UserId, ct);
            form.IsNews = draft.Kind == PublicationKind.News;
            form.ExistingPhotoAlt = draft.PhotoAlt;
            if (ModelState.IsValid)
            {
                var photo = await ReadPhotoAsync(form, ct);
                if (ModelState.IsValid)
                {
                    await workflow.EditDraftAsync(id, UserId,
                        new(form.Title, form.Summary, form.Body, photo, form.PhotoAlt, form.RemovePhoto, form.Category, form.References), ct);
                    return RedirectToAction(nameof(Index));
                }
            }
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }

        ViewData["DraftId"] = id;
        return View(form);
    }

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Photo(int id, CancellationToken ct)
        => await photos.FindForEditorialAsync(id, UserId, IsEditor, ct) is { } photo
            ? File(photo.Bytes, photo.ContentType) : NotFound();

    private async Task<PublicationPhoto?> ReadPhotoAsync(NewsPhotoForm form, CancellationToken ct)
    {
        if (form.Photo is not { } photo)
            return null;

        if (string.IsNullOrWhiteSpace(form.PhotoAlt))
        {
            ModelState.AddModelError(nameof(form.PhotoAlt), "توضیح عکس را وارد کنید.");
            return null;
        }

        if (photo.Length is > 0 and <= PublicationPhoto.MaximumSize)
        {
            await using var stream = photo.OpenReadStream();
            var bytes = new byte[(int)photo.Length];
            await stream.ReadExactlyAsync(bytes, ct);
            if (PublicationPhoto.DetectContentType(bytes) is { } contentType)
                return new PublicationPhoto(bytes, contentType, form.PhotoAlt.Trim());
        }

        ModelState.AddModelError(nameof(form.Photo), "عکس باید JPEG یا PNG و حداکثر ۳ مگابایت باشد.");
        return null;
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

    [Authorize(Roles = "Editor"), HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> PreviewIssue(int id, CancellationToken ct)
    {
        try { return View(await workflow.PreviewIssueAsync(id, ct)); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [Authorize(Roles = "Editor"), HttpPost]
    public async Task<IActionResult> MoveIssueArticle(int id, int articleId, bool? earlier, CancellationToken ct)
    {
        if (!ModelState.IsValid || earlier is null)
            return BadRequest();

        try { await workflow.MoveIssueArticleAsync(id, articleId, earlier.Value, ct); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { TempData["Notice"] = ex.Message; }

        return RedirectToAction(nameof(PreviewIssue), new { id });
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
