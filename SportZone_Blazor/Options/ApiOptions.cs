using System.ComponentModel.DataAnnotations;

namespace SportZone_Blazor.Options;

public class ApiOptions
{
    public const string SectionName = "Api";

    [Required]
    public string BaseUrl { get; set; } = "https://localhost:7057/";

    public string StaticAssetsBaseUri { get; set; } = "https://localhost:7057";

    public Uri GetBaseUri() => new(BaseUrl, UriKind.Absolute);
}

