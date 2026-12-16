using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace MavorIT.Services;

public record Organization(
    Guid OrganisationId, DateTimeOffset AddedAt, string Name, string? Description,
    string? Email, string? Phone1, string? Phone2, string? Address, string? EncryptKey,
    Guid? IdentityUserId);

public record ScannerDevice(
    long ChipId, DateTimeOffset AddedAt, DateTime? LastOnline, string? Name,
    Guid? OrganisationId, string? WifiMac, string? EthernetMac, string? Comment,
    string? Address, short? CodeVersion, string? Model);

// A scanner user can belong to several organizations, with a local id on each
// (Organizations). IdLocal/Organization are only set when it has exactly one.
public record ScannerAppUser(
    long Id, DateTimeOffset CreatedAt, short? IdLocal, Guid? Organization,
    Guid? UserRef, string? FcmToken, string? Email, Guid? IdentityUserId,
    IReadOnlyList<ScannerAppUserOrganization>? Organizations);

public record ScannerAppUserOrganization(Guid OrganisationId, short? IdLocal, DateTimeOffset AddedAt);

public record ScanLog(
    long IdLog, DateTimeOffset AddedAt, short? LocalId, DateTimeOffset? ScanDate,
    long? ChipId, Guid? UserUuid, string? WpaBase64, Guid? OrganisationId);

/// <summary>
/// Thin client for scanner.mavor-it.com, same pattern as AuthApiClient — server-side
/// calls only, using the admin's access token from AdminSessionService.
/// </summary>
public class ScannerApiClient(HttpClient http)
{
    private record ErrorBody(string? Error, string? Detail);

    // --- Organizations ---

    public async Task<IReadOnlyList<Organization>?> GetOrganizationsAsync(string accessToken, CancellationToken ct = default) =>
        await GetAsync<List<Organization>>(accessToken, "api/organizations?take=500", ct);

    public async Task<(bool Ok, string? Error)> CreateOrganizationAsync(string accessToken, object payload, CancellationToken ct = default) =>
        await PostAsync(accessToken, "api/organizations", payload, ct);

    public async Task<(bool Ok, string? Error)> UpdateOrganizationAsync(string accessToken, Guid id, object payload, CancellationToken ct = default) =>
        await PutAsync(accessToken, $"api/organizations/{id}", payload, ct);

    public async Task<bool> DeleteOrganizationAsync(string accessToken, Guid id, CancellationToken ct = default) =>
        await DeleteAsync(accessToken, $"api/organizations/{id}", ct);

    public async Task<bool> RotateEncryptKeyAsync(string accessToken, Guid id, CancellationToken ct = default) =>
        (await PostAsync(accessToken, $"api/organizations/{id}/encrypt-key", null, ct)).Ok;

    public async Task<bool> ClearEncryptKeyAsync(string accessToken, Guid id, CancellationToken ct = default) =>
        await DeleteAsync(accessToken, $"api/organizations/{id}/encrypt-key", ct);

    // --- Scanners ---

    public async Task<IReadOnlyList<ScannerDevice>?> GetScannersAsync(string accessToken, Guid? organisationId = null, CancellationToken ct = default) =>
        await GetAsync<List<ScannerDevice>>(accessToken, $"api/scanners?take=500{(organisationId is null ? "" : $"&organisationId={organisationId}")}", ct);

    public async Task<(bool Ok, string? Error)> CreateScannerAsync(string accessToken, long chipId, object payload, CancellationToken ct = default) =>
        await PostAsync(accessToken, $"api/scanners?chipId={chipId}", payload, ct);

    public async Task<(bool Ok, string? Error)> UpdateScannerAsync(string accessToken, long chipId, object payload, CancellationToken ct = default) =>
        await PutAsync(accessToken, $"api/scanners/{chipId}", payload, ct);

    public async Task<bool> DeleteScannerAsync(string accessToken, long chipId, CancellationToken ct = default) =>
        await DeleteAsync(accessToken, $"api/scanners/{chipId}", ct);

    // --- Scanner users ---

    public async Task<IReadOnlyList<ScannerAppUser>?> GetScannerUsersAsync(string accessToken, Guid? organization = null, CancellationToken ct = default) =>
        await GetAsync<List<ScannerAppUser>>(accessToken, $"api/scanner-users?take=500{(organization is null ? "" : $"&organization={organization}")}", ct);

    public async Task<(bool Ok, string? Error)> CreateScannerUserAsync(string accessToken, object payload, CancellationToken ct = default) =>
        await PostAsync(accessToken, "api/scanner-users", payload, ct);

    public async Task<(bool Ok, string? Error)> UpdateScannerUserAsync(string accessToken, long id, object payload, CancellationToken ct = default) =>
        await PutAsync(accessToken, $"api/scanner-users/{id}", payload, ct);

    public async Task<bool> DeleteScannerUserAsync(string accessToken, long id, CancellationToken ct = default) =>
        await DeleteAsync(accessToken, $"api/scanner-users/{id}", ct);

    // Adds the user to the organization, or sets its local id there if already a member.
    public async Task<(bool Ok, string? Error)> SetScannerUserOrganizationAsync(string accessToken, long id, Guid organisationId, short? idLocal, CancellationToken ct = default) =>
        await PutAsync(accessToken, $"api/scanner-users/{id}/organizations/{organisationId}", new { idLocal }, ct);

    public async Task<bool> RemoveScannerUserOrganizationAsync(string accessToken, long id, Guid organisationId, CancellationToken ct = default) =>
        await DeleteAsync(accessToken, $"api/scanner-users/{id}/organizations/{organisationId}", ct);

    // --- Logs (read + create + delete only — event records aren't edited in place) ---

    public async Task<IReadOnlyList<ScanLog>?> GetLogsAsync(string accessToken, long? chipId = null, Guid? organisationId = null, CancellationToken ct = default)
    {
        var query = "api/logs?take=200";
        if (chipId is not null) query += $"&chipId={chipId}";
        if (organisationId is not null) query += $"&organisationId={organisationId}";
        return await GetAsync<List<ScanLog>>(accessToken, query, ct);
    }

    public async Task<(bool Ok, string? Error)> CreateLogAsync(string accessToken, object payload, CancellationToken ct = default) =>
        await PostAsync(accessToken, "api/logs", payload, ct);

    public async Task<bool> DeleteLogAsync(string accessToken, long idLog, CancellationToken ct = default) =>
        await DeleteAsync(accessToken, $"api/logs/{idLog}", ct);

    // --- plumbing ---

    private async Task<T?> GetAsync<T>(string accessToken, string path, CancellationToken ct) where T : class
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var response = await http.SendAsync(request, ct);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct) : null;
    }

    private async Task<(bool Ok, string? Error)> PostAsync(string accessToken, string path, object? payload, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        if (payload is not null) request.Content = JsonContent.Create(payload);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var response = await http.SendAsync(request, ct);
        if (response.IsSuccessStatusCode) return (true, null);
        var error = await response.Content.ReadFromJsonAsync<ErrorBody>(cancellationToken: ct);
        return (false, error?.Detail ?? error?.Error ?? response.ReasonPhrase);
    }

    private async Task<(bool Ok, string? Error)> PutAsync(string accessToken, string path, object payload, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, path) { Content = JsonContent.Create(payload) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var response = await http.SendAsync(request, ct);
        if (response.IsSuccessStatusCode) return (true, null);
        var error = await response.Content.ReadFromJsonAsync<ErrorBody>(cancellationToken: ct);
        return (false, error?.Detail ?? error?.Error ?? response.ReasonPhrase);
    }

    private async Task<bool> DeleteAsync(string accessToken, string path, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var response = await http.SendAsync(request, ct);
        return response.IsSuccessStatusCode;
    }
}
