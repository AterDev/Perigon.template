namespace Perigon.AspNetCore.Options;

/// <summary>认证方案独立启用。未设置 Enabled 时，仍按配置完整性决定是否注册。</summary>
public sealed class AuthenticationOption
{
    public const string ConfigPath = "Authentication";

    public JwtOption Jwt { get; set; } = new();
    public OAuthOption OAuth { get; set; } = new();
    public ExternalLoginOption Microsoft { get; set; } = new();
    public ExternalLoginOption Google { get; set; } = new();
}

public sealed class ExternalLoginOption
{
    public bool Enabled { get; set; } = true;
    public string? ClientId
    {
        get; set;
    }
    public string? ClientSecret
    {
        get; set;
    }
    public string? CallbackUrl
    {
        get; set;
    }
}
