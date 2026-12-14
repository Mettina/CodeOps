using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;

namespace AddisEats.Api.Auth;

public sealed class AuthStore
{
    private readonly object _gate = new();
    private readonly List<User> _users = [];
    private readonly List<RefreshToken> _refreshTokens = [];
    private int _nextUserId = 1;

    public AuthStore()
    {
        var hasher = new PasswordHasher<User>();
        AddSeedUser("0911111111", "Almaz Bekele", "almaz@example.com", "Customer", hasher);
        AddSeedUser("0922222222", "Sami Tesfaye", "sami@example.com", "Restaurant", hasher, isVerified: true);
        AddSeedUser("0933333333", "Dawit Kebede", "dawit@example.com", "Courier", hasher);
        AddSeedUser("0944444444", "Second Customer", "second@example.com", "Customer", hasher);
    }

    private void AddSeedUser(
        string mobileNumber,
        string fullName,
        string email,
        string role,
        PasswordHasher<User> hasher,
        bool isVerified = false)
    {
        var user = AddUser(mobileNumber, fullName, email, "", role, isVerified);
        user.PasswordHash = hasher.HashPassword(user, "Addis123!");
    }

    public User AddUser(
        string mobileNumber,
        string fullName,
        string email,
        string passwordHash,
        string role,
        bool isVerified = false)
    {
        lock (_gate)
        {
            var user = new User
            {
                Id = _nextUserId++,
                MobileNumber = mobileNumber,
                FullName = fullName,
                Email = email,
                PasswordHash = passwordHash,
                Role = role,
                IsVerified = isVerified
            };
            _users.Add(user);
            return user;
        }
    }

    public User AddUser(
        string mobileNumber,
        string fullName,
        string passwordHash,
        string role,
        bool isVerified = false)
        => AddUser(mobileNumber, fullName, $"{mobileNumber}@example.com", passwordHash, role, isVerified);

    public User? FindByMobile(string mobileNumber)
    {
        lock (_gate) return _users.SingleOrDefault(u =>
            u.MobileNumber.Equals(mobileNumber, StringComparison.Ordinal));
    }

    public User? FindById(int id)
    {
        lock (_gate) return _users.SingleOrDefault(u => u.Id == id);
    }

    public RefreshToken AddRefreshToken(int userId, TimeSpan lifetime)
    {
        lock (_gate)
        {
            var plainToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
            var stored = HashToken(plainToken);
            var storedRow = new RefreshToken
            {
                Token = stored,
                UserId = userId,
                ExpiresUtc = DateTime.UtcNow.Add(lifetime)
            };
            _refreshTokens.Add(storedRow);
            return new RefreshToken
            {
                Token = plainToken,
                UserId = userId,
                ExpiresUtc = storedRow.ExpiresUtc
            };
        }
    }

    public RefreshToken? FindRefreshToken(string plainToken)
    {
        var hash = HashToken(plainToken);
        lock (_gate) return _refreshTokens.SingleOrDefault(t => t.Token == hash);
    }

    public (RefreshTokenRotationResult Result, RefreshToken? NewToken) RotateRefreshToken(
        string plainToken,
        TimeSpan lifetime)
    {
        var hash = HashToken(plainToken);

        lock (_gate)
        {
            var oldRow = _refreshTokens.SingleOrDefault(t => t.Token == hash);
            if (oldRow is null)
                return (RefreshTokenRotationResult.Invalid, null);

            if (oldRow.RevokedUtc is not null)
            {
                foreach (var token in _refreshTokens.Where(t =>
                             t.UserId == oldRow.UserId && t.IsActive))
                    token.RevokedUtc = DateTime.UtcNow;

                return (RefreshTokenRotationResult.Reused, null);
            }

            if (DateTime.UtcNow >= oldRow.ExpiresUtc)
                return (RefreshTokenRotationResult.Expired, null);

            var plainNewToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
            var storedNewToken = new RefreshToken
            {
                Token = HashToken(plainNewToken),
                UserId = oldRow.UserId,
                ExpiresUtc = DateTime.UtcNow.Add(lifetime)
            };

            oldRow.RevokedUtc = DateTime.UtcNow;
            oldRow.ReplacedBy = storedNewToken.Token;
            _refreshTokens.Add(storedNewToken);

            return (RefreshTokenRotationResult.Rotated, new RefreshToken
            {
                Token = plainNewToken,
                UserId = storedNewToken.UserId,
                ExpiresUtc = storedNewToken.ExpiresUtc
            });
        }
    }

    public void RotateRefreshToken(RefreshToken oldRow, RefreshToken newPlainRow)
    {
        lock (_gate)
        {
            oldRow.RevokedUtc = DateTime.UtcNow;
            oldRow.ReplacedBy = HashToken(newPlainRow.Token);
        }
    }

    public void RevokeRefreshToken(string plainToken)
    {
        var row = FindRefreshToken(plainToken);
        if (row is null) return;
        lock (_gate) row.RevokedUtc = DateTime.UtcNow;
    }

    public void RevokeUserRefreshTokens(int userId)
    {
        lock (_gate)
        {
            foreach (var token in _refreshTokens.Where(t => t.UserId == userId && t.IsActive))
                token.RevokedUtc = DateTime.UtcNow;
        }
    }

    public void ChangePassword(User user, string passwordHash)
    {
        lock (_gate)
        {
            user.PasswordHash = passwordHash;
            foreach (var token in _refreshTokens.Where(t => t.UserId == user.Id && t.IsActive))
                token.RevokedUtc = DateTime.UtcNow;
        }
    }

    public static string HashToken(string plainToken)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(plainToken))).ToLowerInvariant();
    }
}

public enum RefreshTokenRotationResult
{
    Rotated,
    Invalid,
    Reused,
    Expired
}
