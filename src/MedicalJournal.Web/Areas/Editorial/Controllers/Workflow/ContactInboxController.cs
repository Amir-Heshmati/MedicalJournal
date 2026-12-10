using MedicalJournal.Application.Contacts;
using MedicalJournal.Web.Areas.Editorial.ViewModels.Contacts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Areas.Editorial.Controllers.Workflow;

[Area("Editorial")]
[Authorize(Roles = "Editor")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("Editorial/Intake/[action]/{id?}")]
public sealed class ContactInboxController(IContactInbox inbox) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Messages(int? p, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        return View(await inbox.MessagesAsync(p ?? 1, ct));
    }

    [HttpPost]
    public async Task<IActionResult> MarkRead(int id, int? p, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        try { await inbox.MarkReadAsync(id, ct); }
        catch (KeyNotFoundException) { return NotFound(); }
        return RedirectToAction(nameof(Messages), new { p });
    }

    [HttpPost, RequestSizeLimit(64 * 1024)]
    public async Task<IActionResult> Reply(int id, int? p, ContactReplyForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest("متن پاسخ را وارد کنید.");

        try { await inbox.ReplyToContactAsync(id, form.Text, ct); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { TempData["ContactNotice"] = ex.Message; }
        return RedirectToAction(nameof(Messages), new { p });
    }
}
