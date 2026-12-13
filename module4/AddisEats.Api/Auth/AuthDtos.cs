using System.ComponentModel.DataAnnotations;
using AddisEats.Api.Validation;

namespace AddisEats.Api.Auth;

public sealed class RegisterRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string FullName { get; init; } = "";

    [Required]
    [EthiopianMobile]
    public string MobileNumber { get; init; } = "";

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; init; } = "";

    [Required]
    [RegularExpression("Customer|Restaurant|Courier")]
    public string Role { get; init; } = "Customer";
}

public sealed class LoginRequest
{
    [Required]
    [EthiopianMobile]
    public string MobileNumber { get; init; } = "";

    [Required]
    public string Password { get; init; } = "";
}

public sealed class RefreshRequest
{
    [Required]
    public string RefreshToken { get; init; } = "";
}

public sealed class LogoutRequest
{
    [Required]
    public string RefreshToken { get; init; } = "";
}

public sealed class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; init; } = "";

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; init; } = "";
}

public sealed record AuthResponse(string AccessToken, string RefreshToken);
