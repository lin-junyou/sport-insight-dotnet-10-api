using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;
using SportInsight.API.Auth;
using SportInsight.API.Contracts;
using SportInsight.API.Filters;
using SportInsight.API.Http;
using SportInsight.API.Middleware;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces;
using SportInsight.Repository;
using SportInsight.Repository.Data;
using SportInsight.Service;
using SportInsight.Service.Auth;

// Load secrets from a repo-root .env (if present) into environment variables.
// ASP.NET configuration then picks them up (e.g. ConnectionStrings__Default, Jwt__Key).
DotNetEnv.Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog(
    (context, config) => config.ReadFrom.Configuration(context.Configuration).WriteTo.Console()
);

// ---- Services ----
builder
    .Services.AddControllers(options => options.Filters.Add<EnvelopeResultFilter>())
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter())
    );

// Model-binding/validation failures (the [ApiController] automatic 400) are returned in
// the standard error envelope instead of ASP.NET's default ValidationProblemDetails.
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context
            .ModelState.Where(kv => kv.Value is not null && kv.Value.Errors.Count > 0)
            .SelectMany(kv =>
                kv.Value!.Errors.Select(e => new ApiFieldError
                {
                    Field = JsonNamingPolicy.CamelCase.ConvertName(kv.Key),
                    Message = string.IsNullOrWhiteSpace(e.ErrorMessage)
                        ? "Invalid value."
                        : e.ErrorMessage,
                    Type = "VALIDATION",
                })
            )
            .ToList();

        var envelope = ApiResponse.Fail(
            ApiErrorCodes.Validation,
            "Request validation failed",
            new ApiErrorDetails { Errors = errors },
            context.HttpContext.GetRequestId()
        );
        return new BadRequestObjectResult(envelope);
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Sport Insight API", Version = "v1" });
    options.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Paste your JWT access token (without the 'Bearer' prefix).",
        }
    );
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        { new OpenApiSecuritySchemeReference("Bearer", document), new List<string>() },
    });
});

builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddApplicationServices(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder
    .Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 6;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddRoles<ApplicationRole>()
    .AddEntityFrameworkStores<AppDbContext>();

var jwt =
    builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

// The JWT signing key is a secret and is never committed. In Development we generate an
// ephemeral key so the app runs with zero config; in any other environment it is required.
if (string.IsNullOrWhiteSpace(jwt.Key))
{
    if (builder.Environment.IsDevelopment())
    {
        jwt.Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        builder.Configuration["Jwt:Key"] = jwt.Key;
        Console.WriteLine(
            "[Dev] Generated an ephemeral JWT signing key. Set Jwt__Key in .env to keep sessions valid across restarts."
        );
    }
    else
    {
        throw new InvalidOperationException(
            "Jwt:Key is not configured. Set Jwt__Key via environment variables / .env."
        );
    }
}

builder
    .Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ClockSkew = TimeSpan.FromSeconds(30),
        };

        // Return the standard error envelope for auth failures (otherwise the framework
        // writes an empty 401/403 body).
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(
                    ApiResponse.Fail(
                        ApiErrorCodes.Unauthorized,
                        "Authentication is required.",
                        details: null,
                        context.HttpContext.GetRequestId()
                    )
                );
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(
                    ApiResponse.Fail(
                        ApiErrorCodes.Forbidden,
                        "You do not have permission to access this resource.",
                        details: null,
                        context.HttpContext.GetRequestId()
                    )
                );
            },
        };
    });

builder.Services.AddAuthorization();

var corsOrigins =
    builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
    ?? new[] { "http://localhost:5173" };
var allowCloudflarePages = builder.Configuration.GetValue<bool>("Cors:AllowCloudflarePages");

builder.Services.AddCors(options =>
    options.AddPolicy(
        "frontend",
        policy =>
            policy
                .SetIsOriginAllowed(origin =>
                    corsOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase)
                    || (
                        allowCloudflarePages
                        && Uri.TryCreate(origin, UriKind.Absolute, out var uri)
                        && uri.Host.EndsWith(".pages.dev", StringComparison.OrdinalIgnoreCase)
                    )
                )
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials()
    )
);

// ---- Rate Limiting ----
// Partitioned by client IP. Two named policies:
//   "comments" – guest comment + guest like  : 10 req / IP / minute
//   "auth"     – register + login            :  5 req / IP / minute
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy(
        "comments",
        httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0,
                }
            )
    );

    options.AddPolicy(
        "auth",
        httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(1),
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0,
                }
            )
    );

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        ctx.HttpContext.Response.ContentType = "application/json";
        await ctx.HttpContext.Response.WriteAsJsonAsync(
            ApiResponse.Fail(
                ApiErrorCodes.RateLimited,
                "請求過於頻繁,請稍後再試。",
                null,
                ctx.HttpContext.GetRequestId()
            ),
            ct
        );
    };
});

var app = builder.Build();

// ---- Pipeline ----
// Resolve real client IP from CF-Connecting-IP (Cloudflare) / X-Forwarded-For before
// anything else reads Connection.RemoteIpAddress (rate limiter, like dedup, logging).
app.UseMiddleware<RealClientIpMiddleware>();
app.UseMiddleware<RequestIdMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Serve uploaded/static files with hardening headers (defense-in-depth against
// content sniffing and any active content slipping through, e.g. SVG).
app.UseStaticFiles(
    new StaticFileOptions
    {
        OnPrepareResponse = ctx =>
        {
            ctx.Context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            ctx.Context.Response.Headers["Content-Security-Policy"] = "default-src 'none'; sandbox";
        },
    }
);
app.UseCors("frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// ---- Database migrate + seed ----
using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

app.Run();
