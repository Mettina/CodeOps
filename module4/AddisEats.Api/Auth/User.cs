namespace AddisEats.Api.Auth;

public sealed class User
{
    public int Id { get; init; }
    public string MobileNumber { get; init; } = "";
    public string Email { get; init; } = "";
    public string FullName { get; init; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; init; } = "";
    public bool IsVerified { get; init; }
}
