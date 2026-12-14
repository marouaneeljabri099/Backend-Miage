using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using UniversiteDomain.Dtos.Securite;
using UniversiteEFDataProvider.Entities;
using UniversiteRestApi.Security;

namespace UniversiteRestApi.Controllers;

[ApiController]
[Route("api/account")]
public sealed class AccountController(UserManager<UniversiteUser> users, SignInManager<UniversiteUser> signIn,
    JwtAccess jwt) : ControllerBase
{
    public sealed record LoginResponse(string Token, int ExpiresIn);

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginDto input)
    {
        var user = await users.FindByEmailAsync(input.Email.Trim());
        if (user is null || !(await signIn.CheckPasswordSignInAsync(user, input.Password, lockoutOnFailure: true)).Succeeded)
            return Unauthorized();
        Response.Headers.CacheControl = "no-store";
        return Ok(new LoginResponse(jwt.Issue(user, await users.GetRolesAsync(user)), jwt.Minutes * 60));
    }
}
