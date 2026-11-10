using System.Security.Claims;
using BuyKo.Api.Contracts;
using BuyKo.Services.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BuyKo.Api.Controllers;

/// <summary>
/// Registration, sign-in and the current user. The session is an HttpOnly cookie (see Program.cs),
/// so the Angular app never handles tokens.
/// </summary>
[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    /// <summary>Creates an account and signs the user in.</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<UserDto>> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await authService.RegisterAsync(new RegisterCommand(request.Email, request.Password, request.Name), ct);
        if (result.User is null)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Користувач з таким email уже існує");
        }

        await SignInAsync(result.User);
        return CreatedAtAction(nameof(Me), result.User);
    }

    /// <summary>Signs in with email and password.</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<UserDto>> Login(LoginRequest request, CancellationToken ct)
    {
        var user = await authService.LoginAsync(request.Email, request.Password, ct);
        if (user is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Невірний email або пароль");
        }

        await SignInAsync(user);
        return user;
    }

    /// <summary>Signs out (removes the session cookie).</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    /// <summary>The signed-in user; 401 when there is no valid session.</summary>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<UserDto>> Me(CancellationToken ct)
    {
        var user = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? await authService.GetByIdAsync(id, ct)
            : null;

        if (user is null)
        {
            // Valid cookie, but the account is gone (in-memory registrations reset on restart).
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Unauthorized();
        }

        return user;
    }

    private Task SignInAsync(UserDto user)
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.Name),
            ],
            CookieAuthenticationDefaults.AuthenticationScheme);

        return HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true });
    }
}
