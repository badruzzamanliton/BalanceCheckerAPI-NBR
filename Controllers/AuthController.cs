using Microsoft.AspNetCore.Mvc;
using BalanceCheckAPI.Models;
using BalanceCheckAPI.Services;
using Swashbuckle.AspNetCore.Annotations;

namespace BalanceCheckAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly ITokenService _tokenService;
    private readonly ILogger<AuthController> _logger;

    // NOTE: In production, use a proper user store (DB / Identity / LDAP).
    // These are demo credentials — replace with your actual auth mechanism.
    private static readonly Dictionary<string, (string PasswordHash, string Role)> _demoUsers = new()
    {
        ["admin"]    = (BCryptHash("Admin@1234"),  "Admin"),
        ["bankuser"] = (BCryptHash("Bank@5678"),   "BankUser"),
        ["readonly"] = (BCryptHash("Read@9012"),   "ReadOnly")
    };

    public AuthController(ITokenService tokenService, ILogger<AuthController> logger)
    {
        _tokenService = tokenService;
        _logger       = logger;
    }

    /// <summary>
    /// Authenticate and obtain a JWT bearer token.
    /// </summary>
    /// <remarks>
    /// **Demo credentials (development only):**
    /// - username: `admin`      / password: `Admin@1234`
    /// - username: `bankuser`   / password: `Bank@5678`
    /// - username: `readonly`   / password: `Read@9012`
    /// </remarks>
    //[HttpPost("login")]
    //[SwaggerOperation(Summary = "Login", Description = "Authenticate user and get JWT token")]
    //[SwaggerResponse(200, "Login successful", typeof(ApiResponse<LoginResponse>))]
    //[SwaggerResponse(401, "Invalid credentials")]
    //[SwaggerResponse(400, "Validation error")]
    //public IActionResult Login([FromBody] LoginRequest request)
    //{
    //    if (!ModelState.IsValid)
    //    {
    //        var errors = ModelState.Values
    //            .SelectMany(v => v.Errors)
    //            .Select(e => e.ErrorMessage)
    //            .ToList();
    //        return BadRequest(ApiResponse<LoginResponse>.FailureResponse("Validation failed.", 400, errors));
    //    }

    //    var username = request.Username.Trim().ToLower();

    //    if (!_demoUsers.TryGetValue(username, out var user))
    //    {
    //        _logger.LogWarning("Login failed - unknown user: {Username}", username);
    //        return Unauthorized(ApiResponse<LoginResponse>.FailureResponse("Invalid username or password.", 401));
    //    }

    //    // Verify password (BCrypt in production; plain compare shown for clarity below)
    //    bool valid = VerifyPassword(request.Password, user.PasswordHash);
    //    if (!valid)
    //    {
    //        _logger.LogWarning("Login failed - wrong password for user: {Username}", username);
    //        return Unauthorized(ApiResponse<LoginResponse>.FailureResponse("Invalid username or password.", 401));
    //    }

    //    var tokenResponse = _tokenService.GenerateToken(request.Username, user.Role);
    //    _logger.LogInformation("User {Username} logged in successfully.", username);

    //    return Ok(ApiResponse<LoginResponse>.SuccessResponse(tokenResponse, "Login successful."));
    //}

    // ── Helpers ─────────────────────────────────────────────────────────────
    private static string BCryptHash(string password)
    {
        // Simple deterministic mock hash for demo; use BCrypt.Net in production
        return Convert.ToBase64String(
            System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(password + "_SALT_MODHBDDH")));
    }

    private static bool VerifyPassword(string plain, string storedHash)
    {
        var computedHash = BCryptHash(plain);
        return string.Equals(computedHash, storedHash, StringComparison.Ordinal);
    }
}
