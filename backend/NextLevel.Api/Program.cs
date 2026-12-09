using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NextLevel.Api.Auth;
using NextLevel.Api.Data;
using NextLevel.Api.Models;
using NextLevel.Api.OpenApi;
using NextLevel.Api.Services;
using NextLevel.Api.Services.Insights;

var builder = WebApplication.CreateBuilder(args);

// =====================================================================
// 1. SERVICES (the DI container, like Angular providers)
//    Lifetimes:  Singleton = one for the whole app,
//                Scoped    = one per HTTP request (DbContext and anything using it),
//                Transient = new every time it is injected.
// =====================================================================

builder.Services
    .AddControllers()
    // Enums travel as text ("Body"), not numbers (0).
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Every error response (400, 401, 404, 500...) uses the standard RFC 9457 ProblemDetails JSON shape.
builder.Services.AddProblemDetails();

builder.Services.AddOpenApi(o => o.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

// --- Database -------------------------------------------------------
// The connection string comes from configuration, so a hosted database can replace SQLite later.
// It is read inside the lambda (lazily) so tests can override it.
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var env = sp.GetRequiredService<IHostEnvironment>();
    options.UseSqlite(ResolveSqlitePath(config.GetConnectionString("Default"), env.ContentRootPath));
});

// --- Authentication (who are you?) and authorization (what may you do?) ---
builder.Services.AddOptions<JwtOptions>()
    .BindConfiguration(JwtOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart(); // fail at startup, not on the first login, if the signing key is missing

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
    {
        bearer.MapInboundClaims = false; // keep "sub" as "sub" instead of a long legacy claim URI
        bearer.TokenValidationParameters = TokenService.CreateValidationParameters(jwt.Value);
    });
builder.Services.AddAuthorization();

// --- Rate limiting: max N login/register calls per IP per minute ---
builder.Services.AddRateLimiter(o => o.RejectionStatusCode = StatusCodes.Status429TooManyRequests);
builder.Services.AddOptions<RateLimiterOptions>()
    .Configure<IConfiguration>((o, config) =>
    {
        var permits = config.GetValue("RateLimiting:AuthPermitsPerMinute", 10);
        o.AddPolicy(RateLimitPolicies.Auth, http => RateLimitPartition.GetFixedWindowLimiter(
            http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = TimeSpan.FromMinutes(1) }));
    });

// --- CORS: only the Angular origin(s) from configuration may call the API from a browser ---
const string WebCorsPolicy = "Web";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddPolicy(WebCorsPolicy, p => p.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

// --- App services ---------------------------------------------------
builder.Services.AddSingleton(TimeProvider.System);                                   // the clock (fake in tests)
builder.Services.AddSingleton<IPasswordHasher<Player>, PasswordHasher<Player>>();      // stateless
builder.Services.AddSingleton<TokenService>();                                         // stateless
builder.Services.AddSingleton<IQuestSuggester, RuleBasedQuestSuggester>();             // swap for an ML model later
builder.Services.AddScoped<AuthService>();                                             // Scoped: uses the DbContext
builder.Services.AddScoped<QuestService>();
builder.Services.AddScoped<CompletionService>();
builder.Services.AddScoped<PlayerService>();
builder.Services.AddScoped<HistoryService>();
builder.Services.AddScoped<InsightsService>();
builder.Services.AddScoped<TrialService>();

var app = builder.Build();

await app.Services.InitializeDatabaseAsync();

// =====================================================================
// 2. HTTP PIPELINE (middleware, runs top to bottom for every request,
//    like a chain of Angular HTTP interceptors; order matters)
// =====================================================================

app.UseExceptionHandler();   // unhandled exception -> logged + 500 ProblemDetails (no stack trace leaked)
app.UseStatusCodePages();    // bare 401/404/... -> ProblemDetails body

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    // Swagger UI: http://localhost:5215/swagger
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Next Level API v1"));
}

// In production the built Angular app is served from wwwroot (one deployable, no CORS needed).
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors(WebCorsPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapFallback("/api/{**path}", () => Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Endpoint not found."));
app.MapFallbackToFile("index.html"); // Angular client-side routes (/history, /quests) -> index.html

app.Run();

// A relative SQLite path is resolved against the project folder, so `dotnet run` from any folder uses the same file.
static string ResolveSqlitePath(string? connectionString, string contentRoot)
{
    var csb = new SqliteConnectionStringBuilder(connectionString
        ?? throw new InvalidOperationException("Missing connection string 'ConnectionStrings:Default'."));
    if (csb.DataSource != ":memory:" && !Path.IsPathRooted(csb.DataSource))
    {
        csb.DataSource = Path.Combine(contentRoot, csb.DataSource);
        Directory.CreateDirectory(Path.GetDirectoryName(csb.DataSource)!);
    }
    return csb.ToString();
}

// Makes Program visible to the test project (WebApplicationFactory<Program>).
public partial class Program;
