using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SportInsight.Core.Interfaces;
using SportInsight.Core.Interfaces.Services;
using SportInsight.Service.Auth;
using SportInsight.Service.Deploy;
using SportInsight.Service.Media;
using SportInsight.Service.Services;
using SportInsight.Service.Turnstile;

namespace SportInsight.Service;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<TurnstileOptions>(
            configuration.GetSection(TurnstileOptions.SectionName)
        );
        services.Configure<AnonymousLikeOptions>(
            configuration.GetSection(AnonymousLikeOptions.SectionName)
        );
        services.AddHttpClient<ITurnstileService, TurnstileService>(c =>
            c.BaseAddress = new Uri("https://challenges.cloudflare.com/")
        );

        services.Configure<DeployHookOptions>(
            configuration.GetSection(DeployHookOptions.SectionName)
        );
        services.AddHttpClient<IDeployHookService, DeployHookService>();
        services.AddSingleton<DeployHookDebouncer>();

        services.AddScoped<IMediaUrlResolver, MediaUrlResolver>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IArticleService, ArticleService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ITagService, TagService>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<ILikeService, LikeService>();
        services.AddScoped<IMediaService, MediaService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<ISettingsService, SettingsService>();

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        return services;
    }
}
