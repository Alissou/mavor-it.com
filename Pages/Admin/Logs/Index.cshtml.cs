using MavorIT.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MavorIT.Pages.Admin.Logs;

[Authorize(Roles = "Admin")]
public class IndexModel(ScannerApiClient scannerApi, AdminSessionService session) : PageModel
{
    public IReadOnlyList<ScanLog> Logs { get; set; } = [];
    public IReadOnlyList<Organization> Organizations { get; set; } = [];
    public IReadOnlyList<ScannerDevice> Scanners { get; set; } = [];
    public string? Error { get; set; }
    public string? StatusMessage { get; set; }

    [BindProperty(SupportsGet = true)]
    public long? ChipId { get; set; }

    [BindProperty(SupportsGet = true)]
    public Guid? OrganisationId { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var loaded = await LoadAsync();
        return loaded ? Page() : RedirectToPage("/Admin/Login");
    }

    public async Task<IActionResult> OnPostDeleteAsync(long idLog)
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return RedirectToPage("/Admin/Login");

        var ok = await scannerApi.DeleteLogAsync(token, idLog);
        StatusMessage = ok ? "Entrée supprimée." : null;
        Error = ok ? null : "Échec de la suppression.";
        await LoadAsync();
        return Page();
    }

    private async Task<bool> LoadAsync()
    {
        var token = await session.GetValidAccessTokenAsync();
        if (token is null) return false;

        var logs = await scannerApi.GetLogsAsync(token, ChipId, OrganisationId);
        Logs = logs ?? [];
        if (logs is null) Error = "Impossible de charger les journaux.";

        Organizations = await scannerApi.GetOrganizationsAsync(token) ?? [];
        Scanners = await scannerApi.GetScannersAsync(token) ?? [];
        return true;
    }
}
