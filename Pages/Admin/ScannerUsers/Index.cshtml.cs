using MavorIT.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MavorIT.Pages.Admin.ScannerUsers;

[Authorize(Roles = "Admin")]
public class IndexModel(ScannerApiClient scannerApi, AuthApiClient authApi, AdminSessionService session) : PageModel
{
    public IReadOnlyList<ScannerAppUser> ScannerUsers { get; set; } = [];
    public IReadOnlyList<Organization> Organizations { get; set; } = [];
    public IReadOnlyList<AdminUser> IdentityUsers { get; set; } = [];
    public string? Error { get; set; }
    public string? StatusMessage { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var loaded = await LoadAsync();
        return loaded ? Page() : RedirectToPage("/Admin/Login");
    }

    public async Task<IActionResult> OnPostCreateAsync(
        short? idLocal, Guid? organization, Guid? userRef, string? fcmToken, string? email, Guid? identityUserId)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return RedirectToPage("/Admin/Login");

        var (ok, error) = await scannerApi.CreateScannerUserAsync(token, new { idLocal, organization, userRef, fcmToken, email, identityUserId });
        StatusMessage = ok ? "Utilisateur scanner créé." : null;
        Error = ok ? null : error ?? "Échec de la création.";
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateAsync(
        long id, short? idLocal, Guid? organization, Guid? userRef, string? fcmToken, string? email, Guid? identityUserId)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return RedirectToPage("/Admin/Login");

        var (ok, error) = await scannerApi.UpdateScannerUserAsync(token, id, new { idLocal, organization, userRef, fcmToken, email, identityUserId });
        StatusMessage = ok ? "Utilisateur scanner mis à jour." : null;
        Error = ok ? null : error ?? "Échec de la mise à jour.";
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(long id)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return RedirectToPage("/Admin/Login");

        var ok = await scannerApi.DeleteScannerUserAsync(token, id);
        StatusMessage = ok ? "Utilisateur scanner supprimé." : null;
        Error = ok ? null : "Échec de la suppression.";
        await LoadAsync();
        return Page();
    }

    private async Task<bool> LoadAsync()
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return false;

        var users = await scannerApi.GetScannerUsersAsync(token);
        ScannerUsers = users ?? [];
        if (users is null) Error = "Impossible de charger les utilisateurs scanner.";

        Organizations = await scannerApi.GetOrganizationsAsync(token) ?? [];
        IdentityUsers = await authApi.GetUsersAsync(token) ?? [];
        return true;
    }
}
