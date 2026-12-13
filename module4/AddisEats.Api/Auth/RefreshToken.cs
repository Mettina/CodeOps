namespace AddisEats.Api.Auth;

public sealed class RefreshToken
{
    public required string Token { get; init; }
    public int UserId { get; init; }
    public DateTime ExpiresUtc { get; init; }
    public DateTime? RevokedUtc { get; set; }
    public string? ReplacedBy { get; set; }
    public bool IsActive => RevokedUtc is null && DateTime.UtcNow < ExpiresUtc;
}
