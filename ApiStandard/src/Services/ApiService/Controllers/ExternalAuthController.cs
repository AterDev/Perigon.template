using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.MicrosoftAccount;

namespace ApiService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExternalAuthController(ILogger<ExternalAuthController> logger,
    IAuthenticationSchemeProvider? schemes = null) : ControllerBase
{
    [HttpGet("signin-microsoft")]
    public Task<ActionResult> SignInMicrosoft(string returnUrl = "/")
    {
        return SignInExternal(MicrosoftAccountDefaults.AuthenticationScheme, returnUrl);
    }

    [HttpGet("signin-google")]
    public Task<ActionResult> SignInGoogle(string returnUrl = "/")
    {
        return SignInExternal(GoogleDefaults.AuthenticationScheme, returnUrl);
    }

    private async Task<ActionResult> SignInExternal(string scheme, string returnUrl)
    {
        if (schemes is null || await schemes.GetSchemeAsync(scheme) is null)
        {
            return NotFound();
        }

        var properties = new AuthenticationProperties
        {
            RedirectUri = Url.Action(nameof(GetToken), new { type = scheme, returnUrl }),
        };
        return Challenge(properties, scheme);
    }

    /// <summary>
    /// GetToken
    /// </summary>
    /// <param name="type"></param>
    /// <param name="returnUrl"></param>
    /// <returns></returns>
    [HttpGet("getToken")]
    public async Task<ActionResult> GetToken(string type, string returnUrl = "/")
    {
        logger.LogInformation("{type} login callback initiated.", type);

        if (type is not (MicrosoftAccountDefaults.AuthenticationScheme or GoogleDefaults.AuthenticationScheme)
            || schemes is null || await schemes.GetSchemeAsync(type) is null)
        {
            return NotFound();
        }

        var result = await HttpContext.AuthenticateAsync(type);
        if (!result.Succeeded)
        {
            logger.LogWarning("External authentication failed for type: {type}", type);
            return BadRequest("External authentication failed.");
        }

        // 提取用户信息
        var externalUser = result.Principal;
        var email = externalUser.FindFirst(ClaimTypes.Email)?.Value;
        var name = externalUser.FindFirst(ClaimTypes.Name)?.Value;
        // TODO:根据信息进行后续处理
        return Ok(new { email, name });
    }
}
