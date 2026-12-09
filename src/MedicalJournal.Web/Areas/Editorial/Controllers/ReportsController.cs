using MedicalJournal.Application.Publishing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Areas.Editorial.Controllers;

[Area("Editorial")]
[Authorize(Roles = "Editor")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ReportsController(IEditorialReports reports) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) => View(await reports.OverviewAsync(ct));
}
