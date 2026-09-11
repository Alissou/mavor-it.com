using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace MavorIT.Services;

public record AuthUser(Guid Id, string Email);

public record AuthResult(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    AuthUser User);

public record AdminUser(
    Guid Id,
    string Email,
    bool EmailConfirmed,
    DateTimeOffset CreatedAt,
    IReadOnlyList<string> Roles,
    string? PhoneNumber,
    string? Address);

/// <summary>
/// Thin client for the separate auth.mavor-it.com API. This site never hands a JWT to
/// the browser — it calls this API server-side on the signed-in admin's behalf, using
/// tokens stashed in claims on this site's own encrypted auth cookie (see AdminSessionService).
/// </summary>
public class AuthApiClient(HttpClient http)
{
    public async Task<AuthResult?> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        var response = await http.PostAsJsonAsync("api/auth/login", new { email, password }, ct);
        if (!response.IsSuccessStatusCode)
            return null;

        return await response.Content.ReadFromJsonAsync<AuthResult>(cancellationToken: ct);
    }

    public async Task<AuthResult?> RefreshAsync(string refreshToken, CancellationToken ct = default)
    {
        var response = await http.PostAsJsonAsync("api/auth/refresh", new { refreshToken }, ct);
        if (!response.IsSuccessStatusCode)
            return null;

        return await response.Content.ReadFromJsonAsync<AuthResult>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<AdminUser>?> GetUsersAsync(string accessToken, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/admin/users");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            return null;

        return await response.Content.ReadFromJsonAsync<List<AdminUser>>(cancellationToken: ct);
    }

    public async Task<bool> DeleteUserAsync(string accessToken, Guid userId, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"api/admin/users/{userId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var response = await http.SendAsync(request, ct);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> RevokeSessionsAsync(string accessToken, Guid userId, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/admin/users/{userId}/revoke-sessions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var response = await http.SendAsync(request, ct);
        return response.IsSuccessStatusCode;
    }

    public async Task<(bool Ok, string? Error)> CreateUserAsync(string accessToken, string email, string password, bool isAdmin, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/admin/users")
        {
            Content = JsonContent.Create(new { email, password, isAdmin }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var response = await http.SendAsync(request, ct);
        if (response.IsSuccessStatusCode)
            return (true, null);

        var error = await response.Content.ReadFromJsonAsync<ErrorBody>(cancellationToken: ct);
        return (false, error?.Detail ?? error?.Error);
    }

    private record ErrorBody(string? Error, string? Detail);

    public async Task<bool> UpdateUserAsync(string accessToken, Guid userId, string? phoneNumber, string? address, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"api/admin/users/{userId}")
        {
            Content = JsonContent.Create(new { phoneNumber, address }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var response = await http.SendAsync(request, ct);
        return response.IsSuccessStatusCode;
    }
}
