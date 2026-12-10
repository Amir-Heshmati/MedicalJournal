using System.Security.Claims;
using MedicalJournal.Application.Contacts;
using MedicalJournal.Application.Publishing.Editorial;
using MedicalJournal.Domain.Content;
using MedicalJournal.Web.Areas.Editorial.ViewModels.Desk;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Areas.Editorial.Controllers.Workflow;

[Area("Editorial")]
[Authorize(Roles = "Author,Editor")]
public sealed class DeskController(IEditorialWorkflow workflow, IContactInbox inbox) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsEditor => User.IsInRole("Editor");


    [HttpGet]
    public async Task<IActionResult> Index(string? q, PublicationStatus? status, string? author, int? p, CancellationToken ct)
    {
        var query = q?.Trim();
        if (!ModelState.IsValid || query?.Length > 160 || author?.Length > 450 ||
            status is { } selected && !Enum.IsDefined(selected))
            return BadRequest();

        if (IsEditor)
            ViewData["UnreadContacts"] = await inbox.UnreadContactsAsync(ct);

        var filter = new DeskFilter(query, status, IsEditor ? author : null, p ?? 1);
        return View(new DeskPage(await workflow.DeskAsync(UserId, IsEditor, filter, ct),
            await workflow.OpenIssuesAsync(ct), UserId, IsEditor, filter,
            IsEditor ? await workflow.DeskAuthorsAsync(ct) : []));
    }
}
