using MavorIT.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MavorIT.Pages.Admin;

[Authorize(Roles = "Admin")]
public class IndexModel(AuthApiClient authApiClient, AdminSessionService session) : PageModel
{
    public IReadOnlyList<AdminUser> Users { get; set; } = [];
    public string? Error { get; set; }
    public string? StatusMessage { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var loaded = await LoadUsersAsync();
        return loaded ? Page() : RedirectToPage("/Admin/Login");
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null)
            return RedirectToPage("/Admin/Login");

        var currentUserId = HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (currentUserId == id.ToString())
        {
            Error = "Vous ne pouvez pas supprimer votre propre compte.";
            await LoadUsersAsync();
            return Page();
        }

        var ok = await authApiClient.DeleteUserAsync(token, id);
        StatusMessage = ok ? "Utilisateur supprimé." : null;
        Error = ok ? null : "Échec de la suppression.";
        await LoadUsersAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostRevokeAsync(Guid id)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null)
            return RedirectToPage("/Admin/Login");

        var ok = await authApiClient.RevokeSessionsAsync(token, id);
        StatusMessage = ok ? "Toutes les sessions de cet utilisateur ont été révoquées." : null;
        Error = ok ? null : "Échec de la révocation des sessions.";
        await LoadUsersAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(string email, string password, bool isAdmin)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null)
            return RedirectToPage("/Admin/Login");

        var (ok, error) = await authApiClient.CreateUserAsync(token, email, password, isAdmin);
        StatusMessage = ok ? $"Utilisateur {email} créé." : null;
        Error = ok ? null : error ?? "Échec de la création.";
        await LoadUsersAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateAsync(Guid id, string? phoneNumber, string? address)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null)
            return RedirectToPage("/Admin/Login");

        var ok = await authApiClient.UpdateUserAsync(token, id, phoneNumber, address);
        StatusMessage = ok ? "Coordonnées mises à jour." : null;
        Error = ok ? null : "Échec de la mise à jour.";
        await LoadUsersAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage("/Admin/Login");
    }

    private async Task<bool> LoadUsersAsync()
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null)
            return false;

        var users = await authApiClient.GetUsersAsync(token);
        if (users is null)
        {
            Error = "Impossible de charger les utilisateurs.";
            Users = [];
            return true;
        }

        Users = users;
        return true;
    }
}
