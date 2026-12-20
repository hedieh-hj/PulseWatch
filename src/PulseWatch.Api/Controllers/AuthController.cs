using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using PulseWatch.Application;
using Microsoft.AspNetCore.RateLimiting;

namespace PulseWatch.Api.Controllers;
[ApiController, EnableRateLimiting("api"), Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _auth; private readonly IConfiguration _configuration;
    public AuthController(IAuthService auth, IConfiguration configuration) { _auth = auth; _configuration = configuration; }
    [HttpPost("register")] public IActionResult Register(AuthRequest request) { if (request.Password.Length < 8) return BadRequest(new { error = "Password must be at least 8 characters." }); try { var user = _auth.Register(request.Email, request.Password); return Ok(Issue(user)); } catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); } }
    [HttpPost("login")] public IActionResult Login(AuthRequest request) { var user = _auth.FindByEmail(request.Email); return user is null || !_auth.Verify(user, request.Password) ? Unauthorized() : Ok(Issue(user)); }
    [HttpPost("refresh")] public IActionResult Refresh(RefreshRequest request) { var user = _auth.FindByRefreshToken(request.RefreshToken); return user is null ? Unauthorized() : Ok(Issue(user)); }
    private object Issue(AuthUser user) { var refresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)); _auth.SetRefreshToken(user, refresh, DateTime.UtcNow.AddDays(30)); var key = _configuration["Jwt:Key"] ?? "dev-only-change-this-key-to-a-long-random-secret-please"; var token = new JwtSecurityTokenHandler().CreateToken(new SecurityTokenDescriptor { Subject = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Email, user.Email) }), Expires = DateTime.UtcNow.AddMinutes(30), SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256) }); return new { accessToken = new JwtSecurityTokenHandler().WriteToken(token), refreshToken = refresh, expiresIn = 1800, user = new { user.Id, user.Email } }; }
}
public sealed record AuthRequest(string Email, string Password);
public sealed record RefreshRequest(string RefreshToken);
