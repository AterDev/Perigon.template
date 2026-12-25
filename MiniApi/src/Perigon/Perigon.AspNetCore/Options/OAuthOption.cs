namespace Perigon.AspNetCore.Options;

public class OAuthOption
{
    public const string ConfigPath = "Authentication:OAuth";
    public bool Enabled { get; set; } = true;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public bool RequireHttpsMetadata { get; set; } = true;
}
