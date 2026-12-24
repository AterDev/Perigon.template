using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using ServiceDefaults;
using System.Text;

namespace ApiTest;

public class AuthenticationTests
{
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
}
