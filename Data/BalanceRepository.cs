using Oracle.ManagedDataAccess.Client;
using BalanceCheckAPI.Models;

namespace BalanceCheckAPI.Data;

public interface IBalanceRepository
{
    Task<bool> CheckHomeBankExistsAsync(string swiftCode);
    Task<BalanceData?> GetAvailableBalanceAsync(string accountNumber, string swiftCode);
}

public class BalanceRepository : IBalanceRepository
{
    private readonly string _connectionString;
    private readonly ILogger<BalanceRepository> _logger;

    public BalanceRepository(IConfiguration configuration, ILogger<BalanceRepository> logger)
    {
        _connectionString = configuration.GetConnectionString("OracleDb")
            ?? throw new InvalidOperationException("Oracle connection string is not configured.");
        _logger = logger;
    }

    /// <summary>
    /// Calls Oracle function: FXN_CHECK_HOME_BANK_EXISTS(p_swift_code)
    /// Returns 1 (bank exists) or 0 (not found).
    /// </summary>
    public async Task<bool> CheckHomeBankExistsAsync(string swiftCode)
    {
        const string sql = "SELECT FXN_CHECK_HOME_BANK_EXISTS(:p_swift_code) FROM DUAL";

        try
        {
            await using var conn = new OracleConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = new OracleCommand(sql, conn);
            cmd.Parameters.Add(new OracleParameter("p_swift_code", OracleDbType.Varchar2)
            {
                Value = swiftCode.ToUpper().Trim()
            });

            var result = await cmd.ExecuteScalarAsync();

            _logger.LogInformation("CheckHomeBankExists: SwiftCode={SwiftCode}, Result={Result}", swiftCode, result);

            return result != null && result != DBNull.Value && Convert.ToInt32(result) == 1;
        }
        catch (OracleException ex)
        {
            _logger.LogError(ex, "Oracle error in CheckHomeBankExistsAsync. SwiftCode={SwiftCode}", swiftCode);
            throw new DataAccessException("Database error while checking bank existence.", ex);
        }
    }

    /// <summary>
    /// Calls Oracle function: FXN_GET_AVAILABLE_BALANCE(p_branch_id, p_account_number)
    /// Returns a REF CURSOR with balance details.
    /// </summary>
    public async Task<BalanceData?> GetAvailableBalanceAsync(string accountNumber, string swiftCode)
    {
        // Oracle function returns a SYS_REFCURSOR
        const string sql = "BEGIN :result := FXN_GET_AVAILABLE_BALANCE(:p_account_number); END;";

        try
        {
            await using var conn = new OracleConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = new OracleCommand(sql, conn);

            // OUT parameter - REF CURSOR
            var cursorParam = new OracleParameter("result", OracleDbType.RefCursor)
            {
                Direction = System.Data.ParameterDirection.ReturnValue
            };
            cmd.Parameters.Add(cursorParam);

            //cmd.Parameters.Add(new OracleParameter("p_branch_id", OracleDbType.Varchar2)
            //{
            //    Value = branchId.Trim()
            //});
            cmd.Parameters.Add(new OracleParameter("p_account_number", OracleDbType.Varchar2)
            {
                Value = accountNumber.Trim()
            });

            await cmd.ExecuteNonQueryAsync();

            using var reader = ((Oracle.ManagedDataAccess.Types.OracleRefCursor)cursorParam.Value).GetDataReader();

            if (await reader.ReadAsync())
            {
                var data = new BalanceData
                {
                    SwiftCode        = swiftCode,
                    //BranchId         = branchId,
                    AccountNumber    = accountNumber,
                    AvailableBalance = reader.IsDBNull(reader.GetOrdinal("AVAILABLE_BALANCE"))
                                        ? 0m
                                        : reader.GetDecimal(reader.GetOrdinal("AVAILABLE_BALANCE")),
                    Currency         = reader.IsDBNull(reader.GetOrdinal("CURRENCY"))
                                        ? "BDT"
                                        : reader.GetString(reader.GetOrdinal("CURRENCY")),
                    AccountStatus    = reader.IsDBNull(reader.GetOrdinal("ACCOUNT_STATUS"))
                                        ? "UNKNOWN"
                                        : reader.GetString(reader.GetOrdinal("ACCOUNT_STATUS")),
                    RetrievedAt      = DateTime.UtcNow
                };

                _logger.LogInformation(
                    "GetAvailableBalance: AccountNumber={AccountNumber}, Balance={Balance}", accountNumber, data.AvailableBalance);

                return data;
            }

            _logger.LogWarning("No balance record found for AccountNumber={AccountNumber}", accountNumber);
            return null;
        }
        catch (OracleException ex)
        {
            _logger.LogError(ex,
                "Oracle error in GetAvailableBalanceAsync. AccountNumber={AccountNumber}", accountNumber);
            throw new DataAccessException("Database error while retrieving balance.", ex);
        }
    }
}

public class DataAccessException : Exception
{
    public DataAccessException(string message, Exception innerException)
        : base(message, innerException) { }
}
