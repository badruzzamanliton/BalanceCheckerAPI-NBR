using BalanceCheckAPI.Configuration;
using BalanceCheckAPI.Data;
using BalanceCheckAPI.Models;

namespace BalanceCheckAPI.Services;

public interface IBalanceService
{
    Task<ApiResponse<BalanceData>> CheckAvailableBalanceAsync(BalanceCheckRequest request);
}

public class BalanceService : IBalanceService
{
    private readonly IBalanceRepository _repository;
    private readonly BankSettings _bankSettings;
    private readonly ILogger<BalanceService> _logger;

    public BalanceService(
        IBalanceRepository repository,
        BankSettings bankSettings,
        ILogger<BalanceService> logger)
    {
        _repository  = repository;
        _bankSettings = bankSettings;
        _logger       = logger;
    }

    public async Task<ApiResponse<BalanceData>> CheckAvailableBalanceAsync(BalanceCheckRequest request)
    {
        // ── 1. Validate date range ─────────────────────────────────────────
        //if (request.FromDate.Date > request.ToDate.Date)
        //{
        //    return ApiResponse<BalanceData>.FailureResponse(
        //        "FromDate cannot be later than ToDate.", 400);
        //}

        //if (request.ToDate.Date > DateTime.UtcNow.Date)
        //{
        //    return ApiResponse<BalanceData>.FailureResponse(
        //        "ToDate cannot be a future date.", 400);
        //}

        // ── 2. Validate SWIFT code matches home bank ───────────────────────
        if (!string.Equals(request.SwiftCode, _bankSettings.HomeBankSwiftCode,
                StringComparison.OrdinalIgnoreCase))
        {
            return ApiResponse<BalanceData>.FailureResponse(
                $"Invalid SWIFT code. Only home bank ({_bankSettings.HomeBankSwiftCode}) is supported.", 400);
        }

        // ── 3. Check if home bank exists in database (Oracle function #1) ──
        _logger.LogInformation("Checking home bank existence for SwiftCode={SwiftCode}", request.SwiftCode);

        bool bankExists;
        try
        {
            bankExists = await _repository.CheckHomeBankExistsAsync(request.SwiftCode);
        }
        catch (DataAccessException ex)
        {
            _logger.LogError(ex, "Failed to check bank existence.");
            return ApiResponse<BalanceData>.FailureResponse(
                "Unable to verify bank information. Please try again later.", 503);
        }

        if (!bankExists)
        {
            return ApiResponse<BalanceData>.FailureResponse(
                $"Home bank with SWIFT code '{request.SwiftCode}' not found in the system.", 404);
        }

        // ── 4. Fetch available balance (Oracle function #2) ────────────────
        _logger.LogInformation(
            "Fetching balance for AccountNumber={AccountNumber}", request.AccountNumber);

        BalanceData? balanceData;
        try
        {
            balanceData = await _repository.GetAvailableBalanceAsync(request.AccountNumber, request.SwiftCode);
        }
        catch (DataAccessException ex)
        {
            _logger.LogError(ex, "Failed to fetch balance data.");
            return ApiResponse<BalanceData>.FailureResponse(
                "Unable to retrieve balance information. Please try again later.", 503);
        }

        if (balanceData is null)
        {
            return ApiResponse<BalanceData>.FailureResponse(
                $"No account found for AccountNumber='{request.AccountNumber}'.", 404);
        }

        return ApiResponse<BalanceData>.SuccessResponse(
            balanceData, "Available balance retrieved successfully.");
    }
}
