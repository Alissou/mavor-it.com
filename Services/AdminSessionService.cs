using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace MavorIT.Services;

public static class AdminClaimTypes
{
    public const string AccessToken = "mavorit:access_token";
    public const string AccessTokenExpiresAt = "mavorit:access_token_expires_at";
    public const string RefreshToken = "mavorit:refresh_token";
}

/// <summary>
/// Keeps the signed-in admin's access token fresh. The access token (short-lived) and
/// refresh token (long-lived) live only as claims inside this site's own encrypted,
/// HttpOnly auth cookie — the browser never sees either. When the access token is close
/// to expiry, this transparently rotates it via the auth API and re-issues the cookie.
/// </summary>
public class AdminSessionService(IHttpContextAccessor httpContextAccessor, AuthApiClient authApiClient)
{
    private static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(1);

    public static ClaimsPrincipal BuildPrincipal(AuthResult auth, IReadOnlyList<string> roles)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, auth.User.Id.ToString()),
            new(ClaimTypes.Email, auth.User.Email),
            new(AdminClaimTypes.AccessToken, auth.AccessToken),
            new(AdminClaimTypes.AccessTokenExpiresAt, auth.AccessTokenExpiresAt.ToString("O", CultureInfo.InvariantCulture)),
            new(AdminClaimTypes.RefreshToken, auth.RefreshToken),
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }

    /// <summary>Returns a valid (non-expired) access token for the current admin, refreshing and
    /// re-issuing the auth cookie first if needed. Returns null if there is no valid session.</summary>
    public async Task<string?> GetValidAccessTokenAsync()
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext?.User.Identity?.IsAuthenticated != true)
            return null;

        var accessToken = httpContext.User.FindFirstValue(AdminClaimTypes.AccessToken);
        var expiresAtRaw = httpContext.User.FindFirstValue(AdminClaimTypes.AccessTokenExpiresAt);
        var refreshToken = httpContext.User.FindFirstValue(AdminClaimTypes.RefreshToken);

        if (accessToken is null || refreshToken is null || expiresAtRaw is null)
            return null;

        var expiresAt = DateTimeOffset.Parse(expiresAtRaw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        if (DateTimeOffset.UtcNow < expiresAt - RefreshMargin)
            return accessToken;

        var refreshed = await authApiClient.RefreshAsync(refreshToken);
        if (refreshed is null)
            return null;

        var roles = httpContext.User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        var principal = BuildPrincipal(refreshed, roles);
        await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        return refreshed.AccessToken;
    }
}
