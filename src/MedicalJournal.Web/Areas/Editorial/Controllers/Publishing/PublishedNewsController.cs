using System.Security.Claims;
using MedicalJournal.Application.Publishing.Editorial;
using MedicalJournal.Web.Areas.Editorial.ViewModels.News;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Areas.Editorial.Controllers.Publishing;

[Area("Editorial")]
[Authorize(Roles = "Editor")]
[Route("Editorial/Desk/[action]/{id?}")]
public sealed class PublishedNewsController(IEditorialWorkflow workflow) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ManageNews(int id, CancellationToken ct)
    {
        try { return View(await workflow.PublishedNewsAsync(id, ct)); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost]
    public Task<IActionResult> CorrectNews(int id, CorrectNewsForm form, CancellationToken ct)
        => ChangePublishedNewsAsync(id, () => workflow.CorrectNewsAsync(id, form.Version, form.Title,
            form.Summary, form.Body, form.Reason, UserId, ct), "اصلاح خبر ثبت شد.");

    [HttpPost]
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
}
