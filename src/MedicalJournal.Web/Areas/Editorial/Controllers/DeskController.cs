using System.Security.Claims;
using MedicalJournal.Domain.Content;
using MedicalJournal.Web.Areas.Editorial.ViewModels;
using MedicalJournal.Application.Publishing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Areas.Editorial.Controllers;

[Area("Editorial")]
[Authorize(Roles = "Author,Editor")]
public sealed class DeskController(IEditorialWorkflow workflow) : Controller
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
}
