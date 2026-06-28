using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace BalanceCheckAPI.Models;

// ─── Auth Models ────────────────────────────────────────────────────────────

public class LoginRequest
{
    [Required]
    [JsonPropertyName("username")]
    public string Username { get; set; } = string.Empty;

    [Required]
    [JsonPropertyName("password")]
    public string Password { get; set; } = string.Empty;
}

public class LoginResponse
{
    [JsonPropertyName("accessToken")]
    public string AccessToken { get; set; } = string.Empty;

    [JsonPropertyName("tokenType")]
    public string TokenType { get; set; } = "Bearer";

    [JsonPropertyName("expiresIn")]
    public int ExpiresIn { get; set; }

    [JsonPropertyName("issuedAt")]
    public DateTime IssuedAt { get; set; }
}

// ─── Balance Check Models ────────────────────────────────────────────────────

public class BalanceCheckRequest
{
    /// <summary>Bank SWIFT Code (e.g., MODHBDDH)</summary>
    [Required]
    [StringLength(11, MinimumLength = 8)]
    [JsonPropertyName("swiftCode")]
    public string SwiftCode { get; set; } = string.Empty;

    /// <summary>Branch ID of the account holding branch</summary>
    //[Required]
    //[JsonPropertyName("branchId")]
    //public string BranchId { get; set; } = string.Empty;

    /// <summary>Account number to check balance for</summary>
    [Required]
    [JsonPropertyName("accountNumber")]
    public string AccountNumber { get; set; } = string.Empty;

    ///// <summary>Statement from date (yyyy-MM-dd)</summary>
    //[Required]
    //[JsonPropertyName("fromDate")]
    //public DateTime FromDate { get; set; }

    ///// <summary>Statement to date (yyyy-MM-dd)</summary>
    //[Required]
    //[JsonPropertyName("toDate")]
    //public DateTime ToDate { get; set; }
}

public class BalanceCheckResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public BalanceData? Data { get; set; }
}

public class BalanceData
{
    [JsonPropertyName("swiftCode")]
    public string SwiftCode { get; set; } = string.Empty;

    //[JsonPropertyName("branchId")]
    //public string BranchId { get; set; } = string.Empty;

    [JsonPropertyName("accountNumber")]
    public string AccountNumber { get; set; } = string.Empty;

    [JsonPropertyName("availableBalance")]
    public decimal AvailableBalance { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = string.Empty;

    [JsonPropertyName("accountStatus")]
    public string AccountStatus { get; set; } = string.Empty;

    [JsonPropertyName("retrievedAt")]
    public DateTime RetrievedAt { get; set; } = DateTime.UtcNow;
}

// ─── Generic API Response Wrapper ────────────────────────────────────────────

public class ApiResponse<T>
{
    [JsonPropertyName("statusCode")]
    public int StatusCode { get; set; }

    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public T? Data { get; set; }

    [JsonPropertyName("errors")]
    public List<string> Errors { get; set; } = [];

    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public static ApiResponse<T> SuccessResponse(T data, string message = "Request processed successfully", int statusCode = 200)
        => new() { Success = true, StatusCode = statusCode, Message = message, Data = data };

    public static ApiResponse<T> FailureResponse(string message, int statusCode = 400, List<string>? errors = null)
        => new() { Success = false, StatusCode = statusCode, Message = message, Errors = errors ?? [] };
}
