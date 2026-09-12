using MavorIT.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MavorIT.Pages.Admin.Scanners;

[Authorize(Roles = "Admin")]
public class IndexModel(ScannerApiClient scannerApi, AdminSessionService session) : PageModel
{
    public IReadOnlyList<ScannerDevice> Scanners { get; set; } = [];
    public IReadOnlyList<Organization> Organizations { get; set; } = [];
    public string? Error { get; set; }
    public string? StatusMessage { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var loaded = await LoadAsync();
        return loaded ? Page() : RedirectToPage("/Admin/Login");
    }

    public async Task<IActionResult> OnPostCreateAsync(
        long chipId, string? name, Guid? organisationId, string? organisationEncryptKey, string? wpaKey,
        string? wifiMac, string? ethernetMac, string? comment, string? address, short? codeVersion, string? model)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return RedirectToPage("/Admin/Login");

        var (ok, error) = await scannerApi.CreateScannerAsync(token, chipId, new
        {
            name,
            organisationId,
            organisationEncryptKey,
            wpaKey,
            wifiMac,
            ethernetMac,
            comment,
            address,
            codeVersion,
            model,
        });
        StatusMessage = ok ? $"Scanner {chipId} créé." : null;
        Error = ok ? null : error ?? "Échec de la création.";
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateAsync(
        long chipId, string? name, Guid? organisationId, string? wpaKey,
        string? wifiMac, string? ethernetMac, string? comment, string? address, short? codeVersion, string? model)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return RedirectToPage("/Admin/Login");

        var (ok, error) = await scannerApi.UpdateScannerAsync(token, chipId, new
        {
            name,
            organisationId,
            wpaKey,
            wifiMac,
            ethernetMac,
            comment,
            address,
            codeVersion,
            model,
        });
        StatusMessage = ok ? "Scanner mis à jour." : null;
        Error = ok ? null : error ?? "Échec de la mise à jour.";
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(long chipId)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return RedirectToPage("/Admin/Login");

        var ok = await scannerApi.DeleteScannerAsync(token, chipId);
        StatusMessage = ok ? "Scanner supprimé." : null;
        Error = ok ? null : "Échec de la suppression (probablement référencé par des journaux).";
        await LoadAsync();
        return Page();
    }

    private async Task<bool> LoadAsync()
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return false;

        var scanners = await scannerApi.GetScannersAsync(token);
        Scanners = scanners ?? [];
        if (scanners is null) Error = "Impossible de charger les scanners.";

        Organizations = await scannerApi.GetOrganizationsAsync(token) ?? [];
        return true;
    }
}
