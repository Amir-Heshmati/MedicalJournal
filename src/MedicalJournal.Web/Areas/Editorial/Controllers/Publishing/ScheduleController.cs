using System.Globalization;
using MedicalJournal.Application.Publishing.Editorial;
using MedicalJournal.Application.Publishing.Scheduling;
using MedicalJournal.Web.Areas.Editorial.Controllers.Workflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Areas.Editorial.Controllers.Publishing;

[Area("Editorial")]
[Authorize(Roles = "Editor")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ScheduleController(IEditorialWorkflow workflow, TimeProvider clock) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Edit(ScheduleKind? kind, int id, CancellationToken ct)
    {
        if (!ModelState.IsValid || kind is null || !Enum.IsDefined(kind.Value))
            return BadRequest();

        try
        {
            ViewData["TimeZone"] = clock.LocalTimeZone;
            return View(await workflow.ScheduleAsync(new ScheduleTarget(kind.Value, id), ct));
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
    }

    [HttpPost]
    public Task<IActionResult> Save(ScheduleKind? kind, int id, string? localTime, CancellationToken ct)
    {
        var zone = clock.LocalTimeZone;
        if (!DateTime.TryParseExact(localTime, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var local) || zone.IsInvalidTime(local) || zone.IsAmbiguousTime(local))
            return Task.FromResult<IActionResult>(BadRequest("تاریخ و ساعت محلی معتبر وارد کنید."));

        var at = TimeZoneInfo.ConvertTimeToUtc(local, zone);
        return ApplyAsync(kind, id, at, ct);
    }

    [HttpPost]
    public Task<IActionResult> Cancel(ScheduleKind? kind, int id, CancellationToken ct)
        => ApplyAsync(kind, id, null, ct);

    private async Task<IActionResult> ApplyAsync(ScheduleKind? kind, int id, DateTimeOffset? at, CancellationToken ct)
    {
        if (!ModelState.IsValid || kind is null || !Enum.IsDefined(kind.Value))
            return BadRequest();

        try { await workflow.SetScheduleAsync(new ScheduleTarget(kind.Value, id), at, ct); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex)
        {
            TempData["Notice"] = ex.Message;
            return RedirectToAction(nameof(Edit), new { kind, id });
        }

        TempData["Notice"] = at.HasValue ? "زمان انتشار ذخیره شد." : "زمان‌بندی انتشار لغو شد.";
        return kind == ScheduleKind.Issue
            ? RedirectToAction(nameof(IssuesController.PreviewIssue), "Issues", new { id })
            : RedirectToAction(nameof(DeskController.Index), "Desk");
    }
}
