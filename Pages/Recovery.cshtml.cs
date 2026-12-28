using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace TickVibe.Pages;

[EnableRateLimiting("reset")]
public class RecoveryModel(UserManager<IdentityUser> users, IEmailSender mail, IConfiguration config) : PageModel
{
    private const string Purpose = "TickVibeEmailRecovery";
    public bool Verify { get; private set; }
    public string? Address { get; private set; }

    public async Task<IActionResult> OnPostAsync(string? email)
    {
        if (string.IsNullOrWhiteSpace(config["Smtp:Host"]) || string.IsNullOrWhiteSpace(config["Smtp:From"]))
        {
            ModelState.AddModelError("", "Email delivery is disabled. Ask the local administrator to configure SMTP.");
            return Page();
        }
        if (string.IsNullOrWhiteSpace(email)) return Page();
        Verify = true;
        Address = email;
        var user = await users.FindByEmailAsync(email);
        if (user is { EmailConfirmed: true, Email: not null })
        {
            var code = await users.GenerateUserTokenAsync(user, TokenOptions.DefaultEmailProvider, Purpose);
            await mail.SendEmailAsync(user.Email, "TickVibe password reset", $"Your temporary code is <strong>{code}</strong>. Do not share it.");
        }
        return Page();
    }

    public async Task<IActionResult> OnPostChangeAsync(string? email, string? code, string? password)
    {
        Verify = true;
        Address = email;
        var user = string.IsNullOrWhiteSpace(email) ? null : await users.FindByEmailAsync(email);
        if (user is not { EmailConfirmed: true } || string.IsNullOrEmpty(password) || code?.Length != 6 ||
            !await users.VerifyUserTokenAsync(user, TokenOptions.DefaultEmailProvider, Purpose, code))
        {
            ModelState.AddModelError("", "Check your email address and code or request a new code.");
            return Page();
        }
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var result = await users.ResetPasswordAsync(user, token, password);
        if (result.Succeeded) return LocalRedirect("/Identity/Account/Login");
        foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
        return Page();
    }
}
