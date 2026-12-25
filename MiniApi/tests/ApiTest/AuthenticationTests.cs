using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using ServiceDefaults;
using System.Text;

namespace ApiTest;

public class AuthenticationTests
{
    [Test]
    [Arguments(false, 200)]
    [Arguments(true, 401)]
    public async Task WebRegistrationWithoutCredentialsProtectsAuthorizedEndpoints(bool protect, int expected)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Clear();
        builder.AddMiddlewareServices();
        await using var host = builder.Build();
        var provider = host.Services;
        var schemes = provider.GetRequiredService<IAuthenticationSchemeProvider>();
        await Assert.That((await schemes.GetDefaultAuthenticateSchemeAsync())?.Name).IsEqualTo("Disabled");

        var app = new ApplicationBuilder(provider);
        app.UseAuthorization();
        app.Run(_ => Task.CompletedTask);
        var context = new DefaultHttpContext { RequestServices = provider };
        if (protect)
        {
            context.SetEndpoint(new Endpoint(null, new EndpointMetadataCollection(new AuthorizeAttribute()), "private"));
        }
        await app.Build()(context);
        await Assert.That(context.Response.StatusCode).IsEqualTo(expected);
    }

    [Test]
    public async Task MissingAuthenticationReturnsUnauthorizedOnChallenge()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthentication(new ConfigurationManager());
        using var provider = services.BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = provider };
        await Assert.That((await context.AuthenticateAsync()).None).IsTrue();
        await context.ChallengeAsync();
        await Assert.That(context.Response.StatusCode).IsEqualTo(401);
    }

    [Test]
    [Arguments(true, true)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(false, false)]
    public async Task ConfiguredTokensAreAccepted(bool jwt, bool oauth)
    {
        var secret = new string('a', 32);
        var localKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var remoteKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(new string('b', 32)));
        var config = new ConfigurationManager
        {
            ["Authentication:Jwt:Sign"] = jwt ? secret : " ",
            ["Authentication:Jwt:ValidIssuer"] = "local",
            ["Authentication:Jwt:ValidAudiences"] = "api",
            ["Authentication:OAuth:Issuer"] = oauth ? "https://example.org" : "",
            ["Authentication:OAuth:Audience"] = "api",
        };
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthentication(config);
        services.Configure<JwtBearerOptions>(jwt && oauth ? "OAuth" : "Bearer", options =>
        {
            if (oauth)
            {
                options.Configuration = new OpenIdConnectConfiguration
                {
                    Issuer = "https://example.org",
                    SigningKeys = { remoteKey },
                };
            }
        });
        using var provider = services.BuildServiceProvider();
        async Task<bool> Accepts(string issuer, SecurityKey key)
        {
            using var scope = provider.CreateScope();
            var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
            var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = issuer,
                Audience = "api",
                SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
            });
            context.Request.Headers.Authorization = "Bearer " + token;
            return (await context.AuthenticateAsync()).Succeeded;
        }

        await Assert.That(await Accepts("local", localKey)).IsEqualTo(jwt);
        await Assert.That(await Accepts("https://example.org", remoteKey)).IsEqualTo(oauth);
        await Assert.That(await Accepts("https://example.org", localKey)).IsFalse();
    }

    [Test]
    public async Task ConfigurationAndCodeOptionsAreAppliedTogether()
    {
        var config = new ConfigurationManager
        {
            ["Authentication:Jwt:Sign"] = new string('a', 32),
            ["Authentication:Jwt:ValidIssuer"] = "from-config",
            ["Authentication:Jwt:ValidAudiences"] = "api",
        };
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddConfiguration(config);
        builder.AddMiddlewareServices();
        builder.Services.PostConfigure<JwtBearerOptions>("Bearer", options => options.SaveToken = false);
        await using var host = builder.Build();
        var provider = host.Services;
        var jwt = provider.GetRequiredService<IOptions<Perigon.AspNetCore.Options.AuthenticationOption>>().Value.Jwt;
        await Assert.That(jwt.ValidIssuer).IsEqualTo("from-config");
        var bearer = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get("Bearer");
        await Assert.That(bearer.SaveToken).IsFalse();
        using var scope = provider.CreateScope();
        var issuer = scope.ServiceProvider.GetRequiredService<Perigon.AspNetCore.Services.JwtService>();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Headers.Authorization = "Bearer " + issuer.GetToken("user", ["User"]);
        await Assert.That((await context.AuthenticateAsync()).Succeeded).IsTrue();
    }

    [Test]
    public async Task ConfigurationCanReplaceLocalJwtWithOAuthAndKeepExternalLogin()
    {
        var configuration = new ConfigurationManager
        {
            ["Authentication:Jwt:Sign"] = new string('a', 32),
            ["Authentication:Jwt:ValidIssuer"] = "local",
            ["Authentication:Jwt:ValidAudiences"] = "api",
            ["Authentication:Google:ClientId"] = "client",
            ["Authentication:Google:ClientSecret"] = "test",
            ["Authentication:Google:CallbackUrl"] = "/signin-google",
        };
        var services = new ServiceCollection();
        configuration["Authentication:Jwt:Enabled"] = "false";
        configuration["Authentication:OAuth:Issuer"] = "https://example.org";
        configuration["Authentication:OAuth:Audience"] = "api";
        services.AddAuthentication(configuration);
        using var provider = services.BuildServiceProvider();
        var schemes = provider.GetRequiredService<IAuthenticationSchemeProvider>();
        await Assert.That((await schemes.GetDefaultAuthenticateSchemeAsync())?.Name).IsEqualTo("Bearer");
        await Assert.That((await schemes.GetDefaultSignInSchemeAsync())?.Name).IsEqualTo("Cookies");
        await Assert.That(await schemes.GetSchemeAsync("Google")).IsNotNull();
        await Assert.That(provider.GetService<Perigon.AspNetCore.Services.JwtService>()).IsNull();
        var bearer = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get("Bearer");
        await Assert.That(bearer.Authority).IsEqualTo("https://example.org");
    }

    [Test]
    public async Task DisabledJwtCannotBeReactivatedByInheritedCredentials()
    {
        var configuration = new ConfigurationManager
        {
            ["Authentication:Jwt:Enabled"] = "false",
            ["Authentication:Jwt:Sign"] = new string('a', 32),
            ["Authentication:Jwt:ValidIssuer"] = "local",
            ["Authentication:Jwt:ValidAudiences"] = "api",
        };
        var services = new ServiceCollection();
        services.AddAuthentication(configuration);
        using var provider = services.BuildServiceProvider();
        var schemes = provider.GetRequiredService<IAuthenticationSchemeProvider>();
        await Assert.That((await schemes.GetDefaultAuthenticateSchemeAsync())?.Name).IsEqualTo("Disabled");
        await Assert.That(await schemes.GetSchemeAsync("Bearer")).IsNull();
    }

    [Test]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    [Arguments(false, false)]
    public async Task ExternalLoginsCanBeSelectedIndependently(bool microsoft, bool google)
    {
        var services = new ServiceCollection();
        var config = new ConfigurationManager();
        foreach (var name in new[] { "Google", "Microsoft" })
        {
            config[$"Authentication:{name}:ClientId"] = "client";
            config[$"Authentication:{name}:ClientSecret"] = "test";
            config[$"Authentication:{name}:CallbackUrl"] = $"/signin-{name.ToLowerInvariant()}";
        }
        config["Authentication:Microsoft:Enabled"] = microsoft.ToString();
        config["Authentication:Google:Enabled"] = google.ToString();
        services.AddAuthentication(config);

        using var provider = services.BuildServiceProvider();
        var schemes = provider.GetRequiredService<IAuthenticationSchemeProvider>();
        await Assert.That(await schemes.GetSchemeAsync("Microsoft") != null).IsEqualTo(microsoft);
        await Assert.That(await schemes.GetSchemeAsync("Google") != null).IsEqualTo(google);
        await Assert.That((await schemes.GetDefaultAuthenticateSchemeAsync())?.Name)
            .IsEqualTo(microsoft || google ? "Cookies" : "Disabled");
    }
}
