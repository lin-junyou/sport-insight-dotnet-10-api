using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;
using SportInsight.API.Auth;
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
    .Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter())
    );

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

var app = builder.Build();

// ---- Pipeline ----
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
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// ---- Database migrate + seed ----
using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

app.Run();
