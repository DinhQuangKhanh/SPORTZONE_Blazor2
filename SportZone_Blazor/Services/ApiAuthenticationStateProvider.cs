using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using SportZone_Blazor.Models;

namespace SportZone_Blazor.Services;

public class ApiAuthenticationStateProvider : AuthenticationStateProvider, IDisposable
{
    private readonly ITokenStore _tokenStore;
    private bool _disposed;

    public ApiAuthenticationStateProvider(ITokenStore tokenStore)
    {
        _tokenStore = tokenStore;
        _tokenStore.StateChanged += HandleStateChanged;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await _tokenStore.GetTokenAsync();
        var user = await _tokenStore.GetUserAsync();

        if (token is null || token.IsExpired)
        {
            if (token?.IsExpired == true)
            {
                await _tokenStore.ClearAsync();
            }

            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
        }

        var claims = new List<Claim>();

        if (!string.IsNullOrWhiteSpace(token.AccessToken))
        {
            claims.AddRange(ParseClaimsFromJwt(token.AccessToken));
        }

        if (user is not null)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, user.UId.ToString()));

            if (!string.IsNullOrWhiteSpace(user.Name))
            {
                claims.Add(new Claim(ClaimTypes.Name, user.Name));
            }

            // Add RoleId as the role claim for authorization (e.g., "2", "3", "4")
            if (user.RoleId.HasValue)
            {
                claims.Add(new Claim(ClaimTypes.Role, user.RoleId.Value.ToString()));
            }
            
            // Also add RoleName for reference (e.g., "Field_Owner", "Admin", "Staff")
            if (!string.IsNullOrWhiteSpace(user.RoleName))
            {
                claims.Add(new Claim("RoleName", user.RoleName));
            }

            if (!string.IsNullOrWhiteSpace(user.UEmail))
            {
                claims.Add(new Claim(ClaimTypes.Email, user.UEmail));
            }
        }

        var identity = new ClaimsIdentity(claims, authenticationType: "jwt");
        var principal = new ClaimsPrincipal(identity);
        return new AuthenticationState(principal);
    }

    public void RefreshAuthenticationState() =>
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

    private void HandleStateChanged() => RefreshAuthenticationState();

    private static IEnumerable<Claim> ParseClaimsFromJwt(string jwt)
    {
        var claims = new List<Claim>();
        var payload = jwt.Split('.')[1];
        var jsonBytes = ParseBase64WithoutPadding(payload);
        var keyValuePairs = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonBytes);

        if (keyValuePairs is null)
        {
            return claims;
        }

        foreach (var kvp in keyValuePairs)
        {
            switch (kvp.Value)
            {
                case JsonElement element when element.ValueKind == JsonValueKind.Array:
                    foreach (var arrayElement in element.EnumerateArray())
                    {
                        claims.Add(new Claim(kvp.Key, arrayElement.ToString()));
                    }
                    break;
                default:
                    claims.Add(new Claim(kvp.Key, kvp.Value?.ToString() ?? string.Empty));
                    break;
            }
        }

        return claims;
    }

    private static byte[] ParseBase64WithoutPadding(string base64)
    {
        var padded = base64.Length switch
        {
            var length when length % 4 == 2 => base64 + "==",
            var length when length % 4 == 3 => base64 + "=",
            _ => base64
        };
        return Convert.FromBase64String(padded.Replace('-', '+').Replace('_', '/'));
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _tokenStore.StateChanged -= HandleStateChanged;
        _disposed = true;
    }
}

