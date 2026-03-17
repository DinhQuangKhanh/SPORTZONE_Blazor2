using System.Text.Json.Serialization;
using SportZone.Shared.DTOs;

namespace SportZone_Blazor.Models;

public class LoginApiResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("token")]
    public string? Token { get; set; }

    [JsonPropertyName("user")]
    public LoginResponseDTO? User { get; set; }

    [JsonPropertyName("facilityInfo")]
    public FacilityInfoLoginDTO? FacilityInfo { get; set; }
}

public class AuthResult
{
    public bool Success { get; init; }
    public string? Error { get; init; }
}

public class AuthToken
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTimeOffset? ExpiresAt { get; set; }

    [JsonIgnore]
    public bool IsExpired => ExpiresAt.HasValue && ExpiresAt <= DateTimeOffset.UtcNow.AddMinutes(-1);
}

public class AuthStateSnapshot
{
    public AuthToken? Token { get; set; }
    public LoginResponseDTO? User { get; set; }
}

