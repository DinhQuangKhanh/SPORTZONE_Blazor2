namespace SportZone_Blazor.Options;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>
    /// Relative path of the login endpoint (defaults to api/Authentication/Login)
    /// </summary>
    public string LoginPath { get; set; } = "api/Authentication/Login";

    /// <summary>
    /// Relative path of the logout endpoint.
    /// </summary>
    public string LogoutPath { get; set; } = "api/Authentication/Logout";

    /// <summary>
    /// Optional validation metadata exposed for future use (issuer/audience).
    /// </summary>
    public string? Audience { get; set; }
    public string? Issuer { get; set; }
}

