using MedicalJournal.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MedicalJournal.Web.Controllers;

[Route("account")]
public sealed class AccountController(SignInManager<IdentityUser> signIn) : Controller
{
    [HttpGet("login")]
    public IActionResult Login(string? returnUrl) => View(new LoginInput { ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null });

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await signIn.PasswordSignInAsync(input.UserName, input.Password, false, true);
            if (result.Succeeded)
                return Url.IsLocalUrl(input.ReturnUrl) ? LocalRedirect(input.ReturnUrl) : RedirectToAction("Index", "Desk", new { area = "Editorial" });

            ModelState.AddModelError("", "ورود انجام نشد. مشخصات را بررسی کنید.");
        }

        return View(input);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet("denied")]
    public IActionResult Denied() => StatusCode(403, "دسترسی به این بخش مجاز نیست.");
}
