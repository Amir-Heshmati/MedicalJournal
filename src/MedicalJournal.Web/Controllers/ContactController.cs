using MedicalJournal.Application.Contacts;
using MedicalJournal.Web.ViewModels.Contacts;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Controllers;

public sealed class ContactController(IContactInbox inbox) : Controller
{
    [HttpGet("/contact")]
    public IActionResult Contact() => View(new ContactForm());

    [HttpPost("/contact"), RequestSizeLimit(64 * 1024)]
    public async Task<IActionResult> Contact(ContactForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(form);

        var token = await inbox.ContactAsync(form.Name, form.Email, form.Subject, form.Body, ct);
        return RedirectToAction(nameof(TrackContact), new { token });
    }

    [HttpGet("/contact/track/{token:guid}"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> TrackContact(Guid token, CancellationToken ct)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        var result = await inbox.TrackContactAsync(token, ct);
        return result is null ? NotFound() : View(result);
    }
}
