using MavorIT.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MavorIT.Pages.Admin.Organizations;

[Authorize(Roles = "Admin")]
public class IndexModel(ScannerApiClient scannerApi, AuthApiClient authApi, AdminSessionService session) : PageModel
{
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
        string name, string? description, string? email, string? phone1, string? phone2, string? address, Guid? identityUserId)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return RedirectToPage("/Admin/Login");

        var (ok, error) = await scannerApi.CreateOrganizationAsync(token, new { name, description, email, phone1, phone2, address, identityUserId });
        StatusMessage = ok ? $"Organisation {name} créée." : null;
        Error = ok ? null : error ?? "Échec de la création.";
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateAsync(
        Guid id, string name, string? description, string? email, string? phone1, string? phone2, string? address, Guid? identityUserId)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return RedirectToPage("/Admin/Login");

        var (ok, error) = await scannerApi.UpdateOrganizationAsync(token, id, new { name, description, email, phone1, phone2, address, identityUserId });
        StatusMessage = ok ? "Organisation mise à jour." : null;
        Error = ok ? null : error ?? "Échec de la mise à jour.";
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return RedirectToPage("/Admin/Login");

        var ok = await scannerApi.DeleteOrganizationAsync(token, id);
        StatusMessage = ok ? "Organisation supprimée." : null;
        Error = ok ? null : "Échec de la suppression (probablement référencée par des scanners, utilisateurs ou journaux).";
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostRotateKeyAsync(Guid id)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return RedirectToPage("/Admin/Login");

        var ok = await scannerApi.RotateEncryptKeyAsync(token, id);
        StatusMessage = ok ? "Nouvelle clé générée." : null;
        Error = ok ? null : "Échec de la génération de la clé.";
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostClearKeyAsync(Guid id)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return RedirectToPage("/Admin/Login");

        var ok = await scannerApi.ClearEncryptKeyAsync(token, id);
        StatusMessage = ok ? "Clé supprimée." : null;
        Error = ok ? null : "Échec de la suppression de la clé.";
        await LoadAsync();
        return Page();
    }

    private async Task<bool> LoadAsync()
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return false;

        var orgs = await scannerApi.GetOrganizationsAsync(token);
        Organizations = orgs ?? [];
        if (orgs is null) Error = "Impossible de charger les organisations.";

        IdentityUsers = await authApi.GetUsersAsync(token) ?? [];
        return true;
    }
}
