# BalanceCheckAPI — ASP.NET Core 8 + Oracle + JWT

> Available balance checking API for **MODHBDDH** home bank with JWT authentication, Swagger UI, and Oracle backend.

---

## 📁 Project Structure

```
BalanceCheckAPI/
├── Controllers/
│   ├── AuthController.cs          # POST /api/v1/auth/login
│   └── BalanceController.cs       # POST /api/v1/balance/check
├── Configuration/
│   └── AppSettings.cs             # JwtSettings, BankSettings POCOs
├── Data/
│   └── BalanceRepository.cs       # Oracle calls (2 DB functions)
├── Middleware/
│   ├── GlobalExceptionMiddleware.cs
│   └── RequestLoggingMiddleware.cs
├── Models/
│   └── Models.cs                  # Request/Response/Wrapper models
├── Services/
│   ├── BalanceService.cs          # Business logic
│   └── TokenService.cs            # JWT generation/validation
├── Database_Setup.sql             # Oracle tables + 2 functions + sample data
├── Program.cs                     # App bootstrap, DI, middleware pipeline
├── appsettings.json
└── BalanceCheckAPI.csproj
```

---

## ⚙️ Prerequisites

| Tool | Version |
|------|---------|
| .NET SDK | 8.0+ |
| Oracle Database | 19c+ |
| Oracle Managed Driver | 23.4 (via NuGet) |

---

## 🚀 Setup

### 1. Configure Oracle Connection

Edit `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "OracleDb": "Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=your-host)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=your-service)));User Id=youruser;Password=yourpass;"
  },
  "JwtSettings": {
    "SecretKey": "YourSuperSecretKeyHereMustBe32CharsOrMore!",
    "Issuer": "BalanceCheckAPI",
    "Audience": "BalanceCheckAPIClients",
    "ExpiryInMinutes": 60
  },
  "BankSettings": {
    "HomeBankSwiftCode": "MODHBDDH"
  }
}
```

### 2. Run Oracle SQL Script

```sql
-- Connect as schema owner (e.g., BANKDB)
@Database_Setup.sql
```

This creates:
- `HOME_BANK_REGISTRY` table
- `ACCOUNT_MASTER` table
- `ACCOUNT_TRANSACTIONS` table
- `FN_CHECK_HOME_BANK_EXISTS(p_swift_code)` function
- `FN_GET_AVAILABLE_BALANCE(p_branch_id, p_account_number, p_from_date, p_to_date)` function
- Sample test data

### 3. Restore & Run

```bash
cd BalanceCheckAPI
dotnet restore
dotnet run
```

Swagger UI opens at **http://localhost:5000**

---

## 🔐 Authentication Flow

```
POST /api/v1/auth/login
  → Returns JWT Bearer token

POST /api/v1/balance/check
  → Requires: Authorization: Bearer <token>
```

### Demo Credentials

| Username   | Password     | Role      |
|------------|--------------|-----------|
| `admin`    | `Admin@1234` | Admin     |
| `bankuser` | `Bank@5678`  | BankUser  |
| `readonly` | `Read@9012`  | ReadOnly  |

> **Note:** Replace with your real user store (DB/LDAP/Identity) in production.

---

## 📡 API Endpoints

### `POST /api/v1/auth/login`

```json
// Request
{
  "username": "bankuser",
  "password": "Bank@5678"
}

// Response 200
{
  "statusCode": 200,
  "success": true,
  "message": "Login successful.",
  "data": {
    "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "tokenType": "Bearer",
    "expiresIn": 3600,
    "issuedAt": "2024-06-04T10:00:00Z"
  }
}
```

---

### `POST /api/v1/balance/check` *(requires JWT)*

```json
// Request
{
  "swiftCode": "MODHBDDH",
  "branchId": "0001",
  "accountNumber": "1234567890",
  "fromDate": "2024-01-01",
  "toDate": "2024-06-30"
}

// Response 200
{
  "statusCode": 200,
  "success": true,
  "message": "Available balance retrieved successfully.",
  "data": {
    "swiftCode": "MODHBDDH",
    "branchId": "0001",
    "accountNumber": "1234567890",
    "fromDate": "2024-01-01T00:00:00Z",
    "toDate": "2024-06-30T00:00:00Z",
    "availableBalance": 125000.00,
    "currency": "BDT",
    "accountStatus": "ACTIVE",
    "retrievedAt": "2024-06-04T10:05:32Z"
  }
}
```

---

## 🏗️ Oracle Functions Reference

### `FN_CHECK_HOME_BANK_EXISTS(p_swift_code VARCHAR2) RETURN NUMBER`
- Returns `1` if bank exists and is active
- Returns `0` if not found or inactive
- Called by API **before** balance lookup

### `FN_GET_AVAILABLE_BALANCE(p_branch_id, p_account_number, p_from_date, p_to_date) RETURN SYS_REFCURSOR`
- Returns a cursor with:
  - `AVAILABLE_BALANCE` — computed opening + credits − debits within range
  - `CURRENCY` — account currency (e.g., BDT)
  - `ACCOUNT_STATUS` — ACTIVE / DORMANT / CLOSED / FROZEN

---

## 🛡️ Security Notes

1. **JWT Secret** — use a 256-bit random key in production; store in environment variables or Azure Key Vault.
2. **HTTPS** — `RequireHttpsMetadata` is `false` only in Development. Always use TLS in production.
3. **Password Hashing** — demo uses SHA-256; replace with **BCrypt.Net-Next** or ASP.NET Core Identity.
4. **Oracle User** — grant only `EXECUTE` on the two functions to the API DB user; no direct table access needed.
5. **CORS** — restrict origins in `Program.cs` for production.

---

## 📝 Logging

Logs are written to:
- **Console** — structured, colored (development)
- **`logs/balance-api-YYYYMMDD.log`** — rolling daily, 30-day retention

Each request gets a unique `X-Request-Id` header for end-to-end tracing.
