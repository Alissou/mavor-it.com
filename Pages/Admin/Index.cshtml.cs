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
            Error = "You cannot delete your own account.";
            await LoadUsersAsync();
            return Page();
        }

        var ok = await authApiClient.DeleteUserAsync(token, id);
        StatusMessage = ok ? "User deleted." : null;
        Error = ok ? null : "Failed to delete user.";
        await LoadUsersAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostRevokeAsync(Guid id)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null)
            return RedirectToPage("/Admin/Login");

        var ok = await authApiClient.RevokeSessionsAsync(token, id);
        StatusMessage = ok ? "All sessions revoked for this user." : null;
        Error = ok ? null : "Failed to revoke sessions.";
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
            Error = "Failed to load users.";
            Users = [];
            return true;
        }

        Users = users;
        return true;
    }
}
