using MedicalJournal.Application.Accounts;
using MedicalJournal.Web.Areas.Editorial.ViewModels.Authors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Areas.Editorial.Controllers.Administration;

[Area("Editorial")]
[Authorize(Roles = "Editor")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthorsController(IAuthorAccounts authors) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) => View(await authors.ListAsync(ct));

    [HttpGet]
    public IActionResult Create() => View(new CreateAuthorForm());

    [HttpPost]
    public async Task<IActionResult> Create(CreateAuthorForm form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await authors.CreateAsync(form.UserName, form.DisplayName, form.Password, form.Role, ct);
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }
        }

        return View(form);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id, CancellationToken ct)
    {
        var account = await authors.FindAsync(id, ct);
        if (account is null)
            return NotFound();

        ViewData["Account"] = account;
        return View(new EditAuthorForm { DisplayName = account.DisplayName ?? "", Disabled = account.Disabled });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(string id, EditAuthorForm form, CancellationToken ct)
    {
        var account = await authors.FindAsync(id, ct);
        if (account is null)
            return NotFound();

        if (ModelState.IsValid)
        {
            try
            {
                await authors.UpdateAsync(id, form.DisplayName, form.Disabled, ct);
                return RedirectToAction(nameof(Index));
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }
        }

        ViewData["Account"] = account;
        return View(form);
    }
}
