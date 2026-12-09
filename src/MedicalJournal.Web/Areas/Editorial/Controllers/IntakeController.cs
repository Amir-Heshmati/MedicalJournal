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
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class IntakeController(IJournalIntake intake, IAuthorAccounts authors, IEditorialWorkflow workflow) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsEditor => User.IsInRole("Editor");

    [HttpGet]
    public async Task<IActionResult> Index(string? q, SubmissionStatus? status, string? reviewer, int? p, CancellationToken ct)
    {
        var query = q?.Trim();
        if (!ModelState.IsValid || query?.Length > 160 || reviewer?.Length > 450 ||
            status is { } selected && !Enum.IsDefined(selected))
            return BadRequest();

        var filter = new SubmissionFilter(query, status, IsEditor ? reviewer : null, p ?? 1);
        return View(new SubmissionQueuePage(await intake.SubmissionsAsync(UserId, IsEditor, filter, ct), filter,
            IsEditor, IsEditor ? await authors.ListAsync(ct) : []));
    }

    [HttpGet]
    public async Task<IActionResult> Submission(int id, CancellationToken ct)
    {
        var item = await intake.SubmissionAsync(id, UserId, IsEditor, ct);
        if (item is null)
            return NotFound();

        var reviewers = IsEditor && item.Status is SubmissionStatus.Received or SubmissionStatus.Assigned
            ? await authors.ListAsync(ct) : [];
        var issues = IsEditor && item.Status == SubmissionStatus.Reviewed
            ? await workflow.OpenIssuesAsync(ct) : [];
        var history = IsEditor ? await intake.SubmissionHistoryAsync(id, ct) : [];
        return View(new SubmissionReviewPage(item, IsEditor, reviewers, issues, history));
    }

    [Authorize(Roles = "Editor"), HttpPost]
    public Task<IActionResult> Assign(int id, string reviewer, CancellationToken ct)
        => ApplyAsync(id, () => intake.AssignAsync(id, reviewer, ct));

    [Authorize(Roles = "Author"), HttpPost]
    public Task<IActionResult> Review(int id, ReviewForm form, CancellationToken ct)
        => ApplyAsync(id, () => intake.ReviewAsync(id, UserId, form.Recommendation, form.Note, ct));

    [Authorize(Roles = "Editor"), HttpPost]
    public Task<IActionResult> Decide(int id, DecisionForm form, CancellationToken ct)
        => ApplyAsync(id, () => intake.DecideAsync(id, form.Accept!.Value, form.IssueId, form.Note, UserId, ct));

    [Authorize(Roles = "Editor"), HttpPost]
    public Task<IActionResult> RequestRevision(int id, DecisionNoteForm form, CancellationToken ct)
        => ApplyAsync(id, () => intake.RequestRevisionAsync(id, form.Note, ct));

    [Authorize(Roles = "Editor"), HttpGet]
    public async Task<IActionResult> Messages(CancellationToken ct) => View(await intake.MessagesAsync(ct));

    [Authorize(Roles = "Editor"), HttpPost]
    public async Task<IActionResult> MarkRead(int id, CancellationToken ct)
    {
        try { await intake.MarkReadAsync(id, ct); }
        catch (KeyNotFoundException) { return NotFound(); }
        return RedirectToAction(nameof(Messages));
    }

    private async Task<IActionResult> ApplyAsync(int id, Func<Task> operation)
    {
        if (!ModelState.IsValid)
            return BadRequest("فرم را کامل کنید.");

        try { await operation(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { TempData["IntakeNotice"] = ex.Message; }
        return RedirectToAction(nameof(Submission), new { id });
    }
}
