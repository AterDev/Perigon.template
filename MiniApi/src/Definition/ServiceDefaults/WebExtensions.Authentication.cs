using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Perigon.AspNetCore.Services;
using System.Text.Encodings.Web;

namespace ServiceDefaults;

public static partial class WebExtensions
{
    private const string LocalScheme = "Jwt";
    private const string OAuthScheme = "OAuth";

    private static IServiceCollection RegisterAuthentication(
        IServiceCollection services, AuthenticationOption options)
    {
        var jwt = options.Jwt;
        var oauth = options.OAuth;
        var useJwt = jwt.Enabled && !string.IsNullOrWhiteSpace(jwt.Sign)
            && !string.IsNullOrWhiteSpace(jwt.ValidIssuer)
            && !string.IsNullOrWhiteSpace(jwt.ValidAudiences);
        var useOAuth = oauth.Enabled && Uri.TryCreate(oauth.Issuer, UriKind.Absolute, out var issuer)
            && (issuer.Scheme == Uri.UriSchemeHttps
                || (!oauth.RequireHttpsMetadata && issuer.Scheme == Uri.UriSchemeHttp))
            && !string.IsNullOrWhiteSpace(oauth.Audience);
        var microsoft = IsConfigured(options.Microsoft);
        var google = IsConfigured(options.Google);
        if (!useJwt && !useOAuth && !microsoft && !google)
        {
            return AddDisabledAuthentication(services);
        }

        const string cookies = CookieAuthenticationDefaults.AuthenticationScheme;
        const string bearer = JwtBearerDefaults.AuthenticationScheme;
        var builder = services.AddAuthentication().AddCookie(cookies);
        services.Configure<AuthenticationOptions>(defaults =>
        {
            defaults.DefaultAuthenticateScheme = useJwt || useOAuth ? bearer : cookies;
            defaults.DefaultChallengeScheme = defaults.DefaultAuthenticateScheme;
            defaults.DefaultSignInScheme = cookies;
        });

        if (useJwt && useOAuth)
        {
            builder.AddScheme<AuthenticationSchemeOptions, CombinedBearerHandler>(
                bearer, options => options.ForwardChallenge = LocalScheme);
        }
        if (useJwt)
        {
            builder.Services.AddScoped<JwtService>();
            AddLocalJwt(builder, useOAuth ? LocalScheme : bearer, jwt);
        }
        if (useOAuth)
        {
            AddOAuthBearer(builder, useJwt ? OAuthScheme : bearer, oauth);
        }

        if (microsoft)
        {
            builder.AddMicrosoftAccount(login =>
            {
                ConfigureLogin(login, options.Microsoft);
                login.AuthorizationEndpoint = "https://login.microsoftonline.com/consumers/oauth2/v2.0/authorize";
                login.TokenEndpoint = "https://login.microsoftonline.com/consumers/oauth2/v2.0/token";
            });
        }
        if (google)
        {
            builder.AddGoogle(login => ConfigureLogin(login, options.Google));
        }
        return services;
    }

    private static void AddLocalJwt(AuthenticationBuilder builder, string scheme, JwtOption jwt)
    {
        builder.AddJwtBearer(scheme, options =>
        {
            options.SaveToken = true;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Sign)),
                ValidIssuer = jwt.ValidIssuer,
                ValidAudience = jwt.ValidAudiences,
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                RequireExpirationTime = true,
                ValidateIssuerSigningKey = true,
            };
        });
    }

    private static void AddOAuthBearer(AuthenticationBuilder builder, string scheme, OAuthOption oauth)
    {
        builder.AddJwtBearer(scheme, options =>
        {
            options.SaveToken = true;
            // 通过签发者的 OIDC 发现文档获取签名密钥。
            options.Authority = oauth.Issuer;
            options.RequireHttpsMetadata = oauth.RequireHttpsMetadata;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = oauth.Issuer,
                ValidAudience = oauth.Audience,
            };
        });
    }

    private static bool IsConfigured(ExternalLoginOption provider)
    {
        return provider.Enabled && !string.IsNullOrWhiteSpace(provider.ClientId)
            && !string.IsNullOrWhiteSpace(provider.ClientSecret)
            && provider.CallbackUrl?.StartsWith('/') == true;
    }

    private static void ConfigureLogin(OAuthOptions options, ExternalLoginOption provider)
    {
        options.ClientId = provider.ClientId!;
        options.ClientSecret = provider.ClientSecret!;
        options.CallbackPath = provider.CallbackUrl;
        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    }

    private static IServiceCollection AddDisabledAuthentication(IServiceCollection services)
    {
        // 无有效配置时仍执行授权检查，受保护接口返回 401。
        services.AddAuthentication("Disabled")
            .AddScheme<AuthenticationSchemeOptions, DisabledAuthenticationHandler>("Disabled", null);
        services.AddOptions<AuthenticationOptions>().Configure<ILoggerFactory>((_, factory) =>
            factory.CreateLogger(typeof(WebExtensions)).LogWarning(
                "Authentication 未配置有效的认证方式，受保护的接口将返回 401。"));
        return services;
    }

    private sealed class DisabledAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }
    }

    // 先在本地验证，失败时再使用 OAuth 的发现文档和签名密钥。
    private sealed class CombinedBearerHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var result = await Context.AuthenticateAsync(LocalScheme);
            return result.Failure == null ? result : await Context.AuthenticateAsync(OAuthScheme);
        }
    }
}
