using MedicalJournal.Web.Areas.Editorial.Controllers.Workflow;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Areas.Editorial.Controllers.Publishing;

public abstract class EditorialChangeController : Controller
{
    protected async Task<IActionResult> ApplyAsync(Func<Task> operation)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        try
        {
            await operation();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            TempData["Notice"] = ex.Message;
        }

        return RedirectToAction(nameof(DeskController.Index), "Desk");
    }
}
