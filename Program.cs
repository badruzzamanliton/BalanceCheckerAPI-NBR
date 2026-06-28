using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Events;
using BalanceCheckAPI.Configuration;
using BalanceCheckAPI.Data;
using BalanceCheckAPI.Middleware;
using BalanceCheckAPI.Services;
using Oracle.ManagedDataAccess.Client;

// Point Oracle client at the folder containing sqlnet.ora
OracleConfiguration.TnsAdmin = AppContext.BaseDirectory;  // copies sqlnet.ora here on build

// ── Bootstrap Serilog early so startup errors are captured ──────────────────
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .WriteTo.File("logs/balance-api-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

try
{
    Log.Information("Starting BalanceCheckAPI...");

    var builder = WebApplication.CreateBuilder(args);

    // ── Serilog ─────────────────────────────────────────────────────────────
    builder.Host.UseSerilog();

    // ── Configuration Binding ────────────────────────────────────────────────
    var jwtSettings = builder.Configuration
        .GetSection("JwtSettings")
        .Get<JwtSettings>()
        ?? throw new InvalidOperationException("JwtSettings are not configured.");

    var bankSettings = builder.Configuration
        .GetSection("BankSettings")
        .Get<BankSettings>()
        ?? new BankSettings();

    builder.Services.AddSingleton(jwtSettings);
    builder.Services.AddSingleton(bankSettings);

    // ── JWT Authentication ───────────────────────────────────────────────────
    var key = Encoding.UTF8.GetBytes(jwtSettings.SecretKey);

    builder.Services
        .AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme    = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata      = !builder.Environment.IsDevelopment();
            options.SaveToken                 = true;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer           = true,
                ValidateAudience         = true,
                ValidateLifetime         = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer              = jwtSettings.Issuer,
                ValidAudience            = jwtSettings.Audience,
                IssuerSigningKey         = new SymmetricSecurityKey(key),
                ClockSkew                = TimeSpan.Zero   // No tolerance on expiry
            };

            // Custom 401 / 403 responses in JSON
            options.Events = new JwtBearerEvents
            {
                OnChallenge = async ctx =>
                {
                    ctx.HandleResponse();
                    ctx.Response.StatusCode      = 401;
                    ctx.Response.ContentType     = "application/json";
                    await ctx.Response.WriteAsync(
                        """{"statusCode":401,"success":false,"message":"Unauthorized. Please provide a valid Bearer token.","errors":[],"data":null}""");
                },
                OnForbidden = async ctx =>
                {
                    ctx.Response.StatusCode  = 403;
                    ctx.Response.ContentType = "application/json";
                    await ctx.Response.WriteAsync(
                        """{"statusCode":403,"success":false,"message":"Forbidden. You do not have permission to access this resource.","errors":[],"data":null}""");
                }
            };
        });

    builder.Services.AddAuthorization();

    // ── Application Services ─────────────────────────────────────────────────
    builder.Services.AddScoped<IBalanceRepository, BalanceRepository>();
    builder.Services.AddScoped<IBalanceService,    BalanceService>();
    builder.Services.AddScoped<ITokenService,      TokenService>();

    // ── Controllers ──────────────────────────────────────────────────────────
    builder.Services.AddControllers()
        .AddJsonOptions(opts =>
        {
            opts.JsonSerializerOptions.PropertyNamingPolicy        = System.Text.Json.JsonNamingPolicy.CamelCase;
            opts.JsonSerializerOptions.DefaultIgnoreCondition      = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
            opts.JsonSerializerOptions.WriteIndented               = builder.Environment.IsDevelopment();
        });

    // ── CORS (adjust origins for production) ─────────────────────────────────
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("DefaultPolicy", policy =>
        {
            if (builder.Environment.IsDevelopment())
                policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
            else
                policy
                    .WithOrigins("https://your-frontend-domain.com")
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
        });
    });

    // ── Swagger / OpenAPI ────────────────────────────────────────────────────
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo
        {
            Title       = "Balance Check API",
            Version     = "v1",
            Description = "API for checking available account balance via Modhumoti home bank (Oracle backend).",
            Contact     = new OpenApiContact
            {
                Name  = "Modhumoti Bank PLC IT Team",
                Email = "badruzzaman@modhumotibankplc.com"
            }
        });

        // Enable XML comments
        var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath))
            c.IncludeXmlComments(xmlPath);

        c.EnableAnnotations();

        // JWT Bearer definition in Swagger UI
        var securityScheme = new OpenApiSecurityScheme
        {
            Name         = "Authorization",
            Type         = SecuritySchemeType.Http,
            Scheme       = "bearer",
            BearerFormat = "JWT",
            In           = ParameterLocation.Header,
            Description  = "Enter your JWT token. Example: `eyJhbGciOiJIUzI1NiIsInR5...`"
        };

        c.AddSecurityDefinition("Bearer", securityScheme);
        c.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id   = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
    });

    // ── Health Checks ─────────────────────────────────────────────────────────
    builder.Services.AddHealthChecks();

    // ════════════════════════════════════════════════════════════════════════
    var app = builder.Build();
    // ════════════════════════════════════════════════════════════════════════

    // ── Middleware Pipeline ──────────────────────────────────────────────────
    app.UseGlobalExceptionHandling();   // Must be first
    app.UseRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "Balance Check API v1");
            c.RoutePrefix       = string.Empty;          // Swagger at root "/"
            c.DocumentTitle     = "Balance Check API";
            c.DisplayRequestDuration();
        });
    }

    app.UseCors("DefaultPolicy");
    app.UseHttpsRedirection();
    app.UseAuthentication();            // Must come before UseAuthorization
    app.UseAuthorization();

    app.MapControllers();
    app.MapHealthChecks("/health");

    Log.Information("BalanceCheckAPI is ready. Swagger: http://localhost:5000");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application failed to start.");
}
finally
{
    Log.CloseAndFlush();
}
