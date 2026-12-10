using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Controllers;

public sealed class JournalController : Controller
{
    [HttpGet("/about")]
    public IActionResult About() => View();

    [HttpGet("/contribute")]
    public IActionResult Contribute() => View();
}
