using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MavorIT.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MavorIT.Pages.Admin;

[AllowAnonymous]
public class LoginModel(AuthApiClient authApiClient) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? Error { get; set; }

    public class InputModel
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var auth = await authApiClient.LoginAsync(Input.Email, Input.Password);
        if (auth is null)
        {
            Error = "Email ou mot de passe invalide.";
            return Page();
        }

        var roles = ReadRolesFromToken(auth.AccessToken);
        if (!roles.Contains("Admin"))
        {
            Error = "Ce compte n'a pas d'accès administrateur.";
            return Page();
        }

        var principal = AdminSessionService.BuildPrincipal(auth, roles);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        return RedirectToPage("/Admin/Index");
    }

    private static List<string> ReadRolesFromToken(string accessToken)
    {
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);
        return jwt.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value).ToList();
    }
}
