using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Prehospitalaria.Web.Models;

namespace Prehospitalaria.Web.Pages.Account;

[AllowAnonymous]
[EnableRateLimiting("login")]
public sealed class LoginModel(SignInManager<AppUser> signIn, UserManager<AppUser> users) : PageModel
{
    [BindProperty] public InputModel Input { get; set; } = new();
    public string? Error { get; private set; }

    public sealed class InputModel
    {
        [Required, StringLength(100)] public string Usuario { get; set; } = string.Empty;
        [Required, DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
    }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        if (!ModelState.IsValid) return Page();

        var user = await users.FindByNameAsync(Input.Usuario.Trim().ToLowerInvariant());
        if (user is null || !user.Activo)
        {
            Error = "Usuario o contraseña incorrectos.";   // mismo mensaje para no revelar cuentas
            return Page();
        }

        var result = await signIn.PasswordSignInAsync(user, Input.Password, isPersistent: false, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            Error = "Cuenta bloqueada temporalmente por intentos fallidos. Intenta más tarde.";
            return Page();
        }
        if (!result.Succeeded)
        {
            Error = "Usuario o contraseña incorrectos.";
            return Page();
        }

        return LocalRedirect(!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
    }
}
