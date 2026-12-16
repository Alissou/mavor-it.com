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

        // An email that already has a scanner user gets the organization added to it.
        var (ok, error) = await scannerApi.CreateScannerUserAsync(token, new { idLocal, organization, userRef, fcmToken, email, identityUserId });
        StatusMessage = ok ? "Utilisateur scanner créé (ou organisation ajoutée à l'utilisateur existant)." : null;
        Error = ok ? null : error ?? "Échec de la création.";
        await LoadAsync();
        return Page();
    }

    // The user's own fields only; organizations are managed per membership below.
    public async Task<IActionResult> OnPostUpdateAsync(
        long id, string? fcmToken, string? email, Guid? identityUserId)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return RedirectToPage("/Admin/Login");

        var (ok, error) = await scannerApi.UpdateScannerUserAsync(token, id, new { fcmToken, email, identityUserId });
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

    public async Task<IActionResult> OnPostAddOrganizationAsync(long id, Guid? addOrganization, short? addIdLocal)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return RedirectToPage("/Admin/Login");

        if (addOrganization is null)
        {
            Error = "Choisissez une organisation.";
        }
        else
        {
            var (ok, error) = await scannerApi.SetScannerUserOrganizationAsync(token, id, addOrganization.Value, addIdLocal);
            StatusMessage = ok ? "Organisation enregistrée pour cet utilisateur." : null;
            Error = ok ? null : error ?? "Échec de l'ajout de l'organisation.";
        }
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostRemoveOrganizationAsync(long id, Guid organisationId)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return RedirectToPage("/Admin/Login");

        var ok = await scannerApi.RemoveScannerUserOrganizationAsync(token, id, organisationId);
        StatusMessage = ok ? "Utilisateur retiré de l'organisation." : null;
        Error = ok ? null : "Échec du retrait de l'organisation.";
        await LoadAsync();
        return Page();
    }

    public IReadOnlyList<ScannerAppUserOrganization> Memberships(ScannerAppUser u) => u.Organizations ?? [];

    public string OrganizationName(Guid id) =>
        Organizations.FirstOrDefault(o => o.OrganisationId == id)?.Name ?? id.ToString()[..8];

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
