using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Options;
using SportZone_Blazor.Models;
using SportZone_Blazor.Options;
using SportZone.Shared.DTOs;

namespace SportZone_Blazor.Services;

public interface IAuthService
{
    Task<AuthResult> LoginAsync(LoginDTO request, CancellationToken cancellationToken = default);
    Task LogoutAsync(CancellationToken cancellationToken = default);
}

public class AuthService : IAuthService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenStore _tokenStore;
    private readonly ApiAuthenticationStateProvider _authenticationStateProvider;
    private readonly JwtOptions _jwtOptions;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        HttpClient httpClient,
        ITokenStore tokenStore,
        ApiAuthenticationStateProvider authenticationStateProvider,
        IOptions<JwtOptions> jwtOptions,
        ILogger<AuthService> logger)
    {
        _httpClient = httpClient;
        _tokenStore = tokenStore;
        _authenticationStateProvider = authenticationStateProvider;
        _jwtOptions = jwtOptions.Value;
        _logger = logger;
    }

    public async Task<AuthResult> LoginAsync(LoginDTO request, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync(_jwtOptions.LoginPath, request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var errorMessage = await ReadErrorAsync(response, cancellationToken);
                return new AuthResult { Success = false, Error = errorMessage };
            }

            var loginResponse = await response.Content.ReadFromJsonAsync<LoginApiResponse>(cancellationToken: cancellationToken);

            if (loginResponse?.Success != true || string.IsNullOrWhiteSpace(loginResponse.Token) || loginResponse.User is null)
            {
                return new AuthResult
                {
                    Success = false,
                    Error = loginResponse?.Message ?? "Đăng nhập thất bại."
                };
            }

            var tokenModel = new AuthToken
            {
                AccessToken = loginResponse.Token,
                ExpiresAt = ExtractExpiry(loginResponse.Token)
            };

            await _tokenStore.SaveAsync(tokenModel, loginResponse.User);
            _authenticationStateProvider.RefreshAuthenticationState();

            return new AuthResult { Success = true };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Login failed");
            return new AuthResult
            {
                Success = false,
                Error = $"Không thể đăng nhập: {ex.Message}"
            };
        }
    }

    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await _tokenStore.GetUserAsync();
            var token = await _tokenStore.GetTokenAsync();

            if (user is not null && token is not null)
            {
                var logoutDto = new LogoutDTO { UId = user.UId, Token = token.AccessToken };
                var request = new HttpRequestMessage(HttpMethod.Post, _jwtOptions.LogoutPath)
                {
                    Content = JsonContent.Create(logoutDto)
                };
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
                await _httpClient.SendAsync(request, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Logout request failed, clearing local state anyway");
        }
        finally
        {
            await _tokenStore.ClearAsync();
            _authenticationStateProvider.RefreshAuthenticationState();
        }
    }

    private static DateTimeOffset? ExtractExpiry(string token)
    {
        try
        {
            var parts = token.Split('.');
            if (parts.Length < 2)
            {
                return null;
            }

            var payload = parts[1];
            var jsonBytes = ParseBase64WithoutPadding(payload);
            var document = JsonDocument.Parse(jsonBytes);
            if (document.RootElement.TryGetProperty("exp", out var expElement) &&
                expElement.ValueKind == JsonValueKind.Number &&
                expElement.TryGetInt64(out var seconds))
            {
                return DateTimeOffset.FromUnixTimeSeconds(seconds);
            }
        }
        catch
        {
            return null;
        }

        return null;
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

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var payload = await response.Content.ReadFromJsonAsync<LoginApiResponse>(cancellationToken: cancellationToken);
            if (!string.IsNullOrWhiteSpace(payload?.Message))
            {
                return payload.Message;
            }
        }
        catch
        {
            // ignored
        }

        return $"Máy chủ trả về mã lỗi {(int)response.StatusCode}";
    }
}

