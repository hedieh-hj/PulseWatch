using System.Collections.Concurrent;
using Microsoft.AspNetCore.Identity;

namespace PulseWatch.Application;

public sealed class AuthUser
{
    public Guid Id { get; init; } = Guid.NewGuid(); public string Email { get; init; } = string.Empty; public string PasswordHash { get; set; } = string.Empty;
    public string? RefreshToken { get; set; } public DateTime? RefreshTokenExpiresAtUtc { get; set; }
}

public interface IAuthService { AuthUser? FindByEmail(string email); AuthUser? FindByRefreshToken(string token); AuthUser Register(string email, string password); bool Verify(AuthUser user, string password); void SetRefreshToken(AuthUser user, string token, DateTime expiresUtc); }
public sealed class InMemoryAuthService : IAuthService
{
    private readonly ConcurrentDictionary<string, AuthUser> _users = new(StringComparer.OrdinalIgnoreCase); private readonly PasswordHasher<AuthUser> _hasher = new();
    public AuthUser? FindByEmail(string email) => _users.TryGetValue(email.Trim(), out var user) ? user : null;
    public AuthUser? FindByRefreshToken(string token) => _users.Values.FirstOrDefault(x => x.RefreshToken == token && x.RefreshTokenExpiresAtUtc > DateTime.UtcNow);
    public AuthUser Register(string email, string password) { var user = new AuthUser { Email = email.Trim().ToLowerInvariant() }; user.PasswordHash = _hasher.HashPassword(user, password); if (!_users.TryAdd(user.Email, user)) throw new InvalidOperationException("Email is already registered."); return user; }
    public bool Verify(AuthUser user, string password) => _hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
    public void SetRefreshToken(AuthUser user, string token, DateTime expiresUtc) { user.RefreshToken = token; user.RefreshTokenExpiresAtUtc = expiresUtc; }
}
