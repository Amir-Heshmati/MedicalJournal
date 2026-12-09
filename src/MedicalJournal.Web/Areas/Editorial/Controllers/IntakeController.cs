using System.Security.Claims;
using MedicalJournal.Application.Publishing;
using MedicalJournal.Domain.Content;
using MedicalJournal.Web.Areas.Editorial.ViewModels;
using MedicalJournal.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Areas.Editorial.Controllers;

[Area("Editorial")]
[Authorize(Roles = "Author,Editor,Reviewer")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class IntakeController(IJournalIntake intake, IAuthorAccounts authors, IEditorialWorkflow workflow, TimeProvider clock) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsEditor => User.IsInRole("Editor");
    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    [HttpGet]
    public async Task<IActionResult> Index(string? q, SubmissionStatus? status, string? reviewer, int? p, CancellationToken ct)
    {
        var query = q?.Trim();
        if (!ModelState.IsValid || query?.Length > 160 || reviewer?.Length > 450 ||
            status is { } selected && !Enum.IsDefined(selected))
            return BadRequest();

        var filter = new SubmissionFilter(query, status, IsEditor ? reviewer : null, p ?? 1);
        return View(new SubmissionQueuePage(await intake.SubmissionsAsync(UserId, IsEditor, filter, ct), filter,
            IsEditor, IsEditor ? await authors.ListAsync(ct) : [], Today));
    }

    [HttpGet]
    public async Task<IActionResult> Submission(int id, CancellationToken ct)
    {
        var item = await intake.SubmissionAsync(id, UserId, IsEditor, ct);
        if (item is null)
            return NotFound();

        var reviewers = IsEditor && item.Status is SubmissionStatus.Received or SubmissionStatus.Assigned
            ? (await authors.ListAsync(ct)).Where(account => account.IsReviewer && !account.Disabled).ToList() : [];
        var issues = IsEditor && item.Status == SubmissionStatus.Reviewed
            ? (await workflow.OpenIssuesAsync(ct)).Where(issue => issue.ScheduledAt is null).ToList() : [];
        var history = IsEditor ? await intake.SubmissionHistoryAsync(id, ct) : [];
        return View(new SubmissionReviewPage(item, IsEditor, reviewers, issues, history, Today));
    }

    [Authorize(Roles = "Editor"), HttpPost]
    public Task<IActionResult> Assign(int id, AssignReviewForm form, CancellationToken ct)
        => ApplyAsync(id, () => intake.AssignAsync(id, form.Reviewer, form.DueOn!.Value, ct));

    [Authorize(Roles = "Author,Reviewer"), HttpPost]
    public Task<IActionResult> Review(int id, ReviewForm form, CancellationToken ct)
        => ApplyAsync(id, () => intake.ReviewAsync(id, UserId, form.Recommendation, form.Note, ct));

    [Authorize(Roles = "Editor"), HttpPost]
    public Task<IActionResult> Decide(int id, DecisionForm form, CancellationToken ct)
        => ApplyAsync(id, () => intake.DecideAsync(id, form.Accept!.Value, form.IssueId, form.Note, UserId, ct));

    [Authorize(Roles = "Editor"), HttpPost]
    public Task<IActionResult> RequestRevision(int id, DecisionNoteForm form, CancellationToken ct)
        => ApplyAsync(id, () => intake.RequestRevisionAsync(id, form.Note, ct));

    [Authorize(Roles = "Editor"), HttpGet]
    public async Task<IActionResult> Messages(int? p, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        return View(await intake.MessagesAsync(p ?? 1, ct));
    }

    [Authorize(Roles = "Editor"), HttpPost]
    public async Task<IActionResult> MarkRead(int id, int? p, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        try { await intake.MarkReadAsync(id, ct); }
        catch (KeyNotFoundException) { return NotFound(); }
        return RedirectToAction(nameof(Messages), new { p });
    }

    [Authorize(Roles = "Editor"), HttpPost, RequestSizeLimit(64 * 1024)]
    public async Task<IActionResult> Reply(int id, int? p, ContactReplyForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest("متن پاسخ را وارد کنید.");

        try { await intake.ReplyToContactAsync(id, form.Text, ct); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { TempData["ContactNotice"] = ex.Message; }
        return RedirectToAction(nameof(Messages), new { p });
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
