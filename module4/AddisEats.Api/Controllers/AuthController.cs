using AddisEats.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using Microsoft.AspNetCore.RateLimiting;

namespace AddisEats.Api.Controllers;

[ApiController]
[Tags("Authentication")]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthStore _store;
    private readonly TokenService _tokens;
    private readonly JwtOptions _jwt;
    private readonly PasswordHasher<User> _passwordHasher = new();

    public AuthController(AuthStore store, TokenService tokens, IOptions<JwtOptions> jwt)
    {
        _store = store;
        _tokens = tokens;
        _jwt = jwt.Value;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public IActionResult Register(RegisterRequest request)
    {
        if (_store.FindByMobile(request.MobileNumber) is not null)
            return Conflict(new { code = "MOBILE_NUMBER_EXISTS" });

        var user = _store.AddUser(request.MobileNumber, request.FullName, "", "Customer");
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
        return StatusCode(StatusCodes.Status201Created, new
        {
            id = user.Id,
            fullName = user.FullName,
            mobileNumber = user.MobileNumber,
            role = user.Role
        });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Login(LoginRequest request)
    {
        var user = _store.FindByMobile(request.MobileNumber);
        if (user is null)
            return Unauthorized(new { message = "Invalid phone or password." });

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Invalid phone or password." });

        return Ok(IssuePair(user));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Refresh(RefreshRequest request)
    {
        var (result, newPlainRow) = _store.RotateRefreshToken(
            request.RefreshToken,
            TimeSpan.FromDays(_jwt.RefreshTokenDays));

        if (result == RefreshTokenRotationResult.Invalid)
            return Unauthorized(new { message = "Invalid refresh token." });
        if (result == RefreshTokenRotationResult.Reused)
            return Unauthorized(new { message = "Refresh token reuse detected." });
        if (result == RefreshTokenRotationResult.Expired)
            return Unauthorized(new { message = "Refresh token expired." });

        var user = _store.FindById(newPlainRow!.UserId);
        if (user is null)
            return Unauthorized(new { message = "Invalid refresh token." });

        return Ok(new AuthResponse(
            _tokens.CreateAccessToken(user),
            newPlainRow.Token));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Logout(LogoutRequest request)
    {
        var row = _store.FindRefreshToken(request.RefreshToken);
        if (row is null)
            return Unauthorized(new { message = "Invalid refresh token." });

        _store.RevokeRefreshToken(request.RefreshToken);
        return NoContent();
    }

    [Authorize]
    [HttpPost("change-password")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult ChangePassword(ChangePasswordRequest request)
    {
        var userIdValue = User.FindFirstValue("sub");
        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        var user = _store.FindById(userId);
        if (user is null)
            return Unauthorized();

        var verification = _passwordHasher.VerifyHashedPassword(
            user, user.PasswordHash, request.CurrentPassword);
        if (verification == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Invalid current password." });

        var newHash = _passwordHasher.HashPassword(user, request.NewPassword);
        _store.ChangePassword(user, newHash);
        return NoContent();
    }

    private AuthResponse IssuePair(User user)
    {
        var refresh = _store.AddRefreshToken(user.Id, TimeSpan.FromDays(_jwt.RefreshTokenDays));
        return new AuthResponse(_tokens.CreateAccessToken(user), refresh.Token);
    }
}
