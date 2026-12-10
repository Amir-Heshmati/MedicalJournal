using MedicalJournal.Web.ViewModels.Account;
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
            var account = await signIn.UserManager.FindByNameAsync(input.UserName);
            if (account is not null && (await signIn.PasswordSignInAsync(account, input.Password, false, true)).Succeeded)
            {
                if (Url.IsLocalUrl(input.ReturnUrl))
                    return LocalRedirect(input.ReturnUrl);

                var roles = await signIn.UserManager.GetRolesAsync(account);
                var controller = roles.Contains("Reviewer") && !roles.Contains("Author") && !roles.Contains("Editor") ? "Intake" : "Desk";
                return RedirectToAction("Index", controller, new { area = "Editorial" });
            }

            ModelState.AddModelError("", "ورود انجام نشد. نام کاربری و رمز عبور را بررسی کنید.");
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
