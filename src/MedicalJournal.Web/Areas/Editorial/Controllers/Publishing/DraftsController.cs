using System.Security.Claims;
using MedicalJournal.Application.Publishing.Drafts;
using MedicalJournal.Application.Publishing.Editorial;
using MedicalJournal.Application.Publishing.Reading;
using MedicalJournal.Domain.Content;
using MedicalJournal.Web.Areas.Editorial.Controllers.Workflow;
using MedicalJournal.Web.Areas.Editorial.ViewModels.Drafts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Areas.Editorial.Controllers.Publishing;

[Area("Editorial")]
[Authorize(Roles = "Author,Editor")]
[Route("Editorial/Desk/[action]/{id?}")]
public sealed class DraftsController(IEditorialWorkflow workflow, IPublicationPhotos photos) : EditorialChangeController
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsEditor => User.IsInRole("Editor");


    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct)
        => View(new DraftForm { Issues = (await workflow.OpenIssuesAsync(ct)).Where(issue => issue.ScheduledAt is null).ToList() });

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
                    return RedirectToAction(nameof(DeskController.Index), "Desk");
                }
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
        }

        form.Issues = (await workflow.OpenIssuesAsync(ct)).Where(issue => issue.ScheduledAt is null).ToList();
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
                    return RedirectToAction(nameof(DeskController.Index), "Desk");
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
            return Task.FromResult<IActionResult>(RedirectToAction(nameof(DeskController.Index), "Desk"));
        }

        return ApplyAsync(() => workflow.RequestRevisionAsync(id, form.Note, ct));
    }

    [HttpPost]
    public Task<IActionResult> Change(int id, EditorialAction? transition, CancellationToken ct)
        => transition is { } action ? ApplyAsync(() => workflow.ChangeAsync(id, action, UserId, IsEditor, ct)) : Task.FromResult<IActionResult>(BadRequest());
}
