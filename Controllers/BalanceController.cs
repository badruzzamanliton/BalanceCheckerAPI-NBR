using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BalanceCheckAPI.Models;
using BalanceCheckAPI.Services;
using Swashbuckle.AspNetCore.Annotations;

namespace BalanceCheckAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
//[Authorize]   // All endpoints require a valid JWT
public class BalanceController : ControllerBase
{
    private readonly IBalanceService _balanceService;
    private readonly ILogger<BalanceController> _logger;

    public BalanceController(IBalanceService balanceService, ILogger<BalanceController> logger)
    {
        _balanceService = balanceService;
        _logger         = logger;
    }

    /// <summary>
    /// Check available account balance for a given date range.
    /// </summary>
    /// <remarks>
    /// **Flow:**
    /// 1. Validates the SWIFT code matches the home bank (`MODHBDDH`).
    /// 2. Calls Oracle function `FXN_CHECK_HOME_BANK_EXISTS` to verify bank record.
    /// 3. Calls Oracle function `FXN_GET_AVAILABLE_BALANCE` to retrieve balance.
    ///
    /// **Authorization:** Requires a valid Bearer JWT token (all roles allowed).
    ///
    /// **Sample request:**
    /// ```json
    /// {
    ///   "swiftCode": "MODHBDDH",
    ///   "branchId": "0001",
    ///   "accountNumber": "1234567890"
    /// }
    /// ```
    /// </remarks>
    [HttpPost("check")]
    public async Task<IActionResult> CheckBalance([FromBody] BalanceCheckRequest request)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            return BadRequest(ApiResponse<BalanceData>.FailureResponse("Validation failed.", 400, errors));
        }

        var callerUser = User.Identity?.Name ?? "unknown";
        _logger.LogInformation(
            "Balance check initiated by User={User}, SwiftCode={Swift}, Account={Account}",
            callerUser, request.SwiftCode, request.AccountNumber);

        var result = await _balanceService.CheckAvailableBalanceAsync(request);

        return result.StatusCode switch
        {
            200 => Ok(result),
            400 => BadRequest(result),
            404 => NotFound(result),
            503 => StatusCode(503, result),
            _   => StatusCode(result.StatusCode, result)
        };
    }
}
