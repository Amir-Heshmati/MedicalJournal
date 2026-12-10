using MedicalJournal.Application.Manuscripts;
using MedicalJournal.Web.ViewModels.Manuscripts;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Controllers;

public sealed class ManuscriptsController(IManuscriptIntake intake) : Controller
{
    [HttpGet("/submit")]
    public IActionResult Submit() => View(new SubmissionForm());

    [HttpPost("/submit"), RequestSizeLimit(512 * 1024)]
    public async Task<IActionResult> Submit(SubmissionForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(form);

        var token = await intake.SubmitAsync(form.Name, form.Email, form.Title, form.Summary, form.Body, form.References, ct);
        return RedirectToAction(nameof(Track), new { token });
    }

    [HttpGet("/submission/{token:guid}"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Track(Guid token, CancellationToken ct)
    {
        var result = await intake.TrackAsync(token, ct);
        ViewData["Token"] = token;
        return result is null ? NotFound() : View(result);
    }

    [HttpPost("/submission/{token:guid}/revise"), RequestSizeLimit(512 * 1024)]
    public async Task<IActionResult> Resubmit(Guid token, ResubmitForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest("فرم اصلاح را کامل کنید.");

        try { await intake.ResubmitAsync(token, form.Title, form.Summary, form.Body, form.References, ct); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { TempData["IntakeNotice"] = ex.Message; }
        return RedirectToAction(nameof(Track), new { token });
    }
}
