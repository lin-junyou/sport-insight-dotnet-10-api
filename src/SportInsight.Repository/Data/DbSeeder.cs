using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SportInsight.Core.Common;
using SportInsight.Core.Entities;
using SportInsight.Core.Enums;

namespace SportInsight.Repository.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default
    )
    {
        var db = services.GetRequiredService<AppDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var options = services.GetRequiredService<IOptions<SeedOptions>>().Value;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        await db.Database.MigrateAsync(cancellationToken);

        // Roles
        foreach (var role in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new ApplicationRole(role));
        }

        // Admin user — only seeded when credentials are explicitly configured.
        // There are NO default credentials in the repo; supply them via .env / environment.
        ApplicationUser? admin = null;
        if (
            !string.IsNullOrWhiteSpace(options.AdminEmail)
            && !string.IsNullOrWhiteSpace(options.AdminPassword)
        )
        {
            admin = await userManager.FindByEmailAsync(options.AdminEmail);
            if (admin is null)
            {
                admin = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = options.AdminEmail,
                    Email = options.AdminEmail,
                    EmailConfirmed = true,
                    DisplayName = options.AdminDisplayName,
                };
                var result = await userManager.CreateAsync(admin, options.AdminPassword);
                if (!result.Succeeded)
                {
                    logger.LogError(
                        "Failed to seed admin user: {Errors}",
                        string.Join("; ", result.Errors.Select(e => e.Description))
                    );
                    return;
                }
                await userManager.AddToRolesAsync(
                    admin,
                    new[] { RoleNames.Admin, RoleNames.Editor }
                );
            }
        }
        else
        {
            logger.LogWarning(
                "Admin seeding skipped: set Seed__AdminEmail and Seed__AdminPassword (e.g. in .env) to create an admin account."
            );
        }

        // EN Categories
        if (!await db.Categories.AnyAsync(cancellationToken))
        {
            var seedCategories = new[]
            {
                ("Training Science", "Evidence-based training methods and periodization."),
                ("Sports Nutrition", "Fueling, hydration, and recovery nutrition."),
                ("Wearable Tech", "Devices, sensors, and data for athletes."),
                ("Injury Prevention", "Biomechanics, mobility, and rehab insights."),
            };

            foreach (var (name, desc) in seedCategories)
            {
                db.Categories.Add(
                    new Category
                    {
                        Id = Guid.NewGuid(),
                        Name = name,
                        Slug = Slug.Generate(name),
                        Description = desc,
                        Language = "en",
                    }
                );
            }
            await db.SaveChangesAsync(cancellationToken);
        }

        // zh-TW Categories
        if (!await db.Categories.AnyAsync(c => c.Language == "zh-TW", cancellationToken))
        {
            var zhCategories = new[]
            {
                ("訓練科學", "training-science-zh", "基於實證的訓練方法與週期化。"),
                ("運動營養", "sports-nutrition-zh", "補給、水分與恢復營養。"),
                ("穿戴科技", "wearable-tech-zh", "運動員使用的裝置、感測器與數據。"),
                ("傷害預防", "injury-prevention-zh", "生物力學、活動度與復健洞察。"),
            };

            foreach (var (name, slug, desc) in zhCategories)
            {
                db.Categories.Add(
                    new Category
                    {
                        Id = Guid.NewGuid(),
                        Name = name,
                        Slug = slug,
                        Description = desc,
                        Language = "zh-TW",
                    }
                );
            }
            await db.SaveChangesAsync(cancellationToken);
        }

        // EN Sample article — needs an author, so only when an admin was seeded.
        if (
            options.SeedSampleContent
            && admin is not null
            && !await db.Articles.AnyAsync(cancellationToken)
        )
        {
            var category = await db.Categories.FirstAsync(
                c => c.Language == "en",
                cancellationToken
            );
            var tag = new Tag
            {
                Id = Guid.NewGuid(),
                Name = "VO2 Max",
                Slug = Slug.Generate("VO2 Max"),
                Language = "en",
            };
            db.Tags.Add(tag);

            var article = new Article
            {
                Id = Guid.NewGuid(),
                Title = "Welcome to Sport Insight",
                Slug = Slug.Generate("Welcome to Sport Insight"),
                Summary =
                    "A first look at how data and sports science come together on this platform.",
                ContentMarkdown =
                    "# Welcome to Sport Insight\n\n"
                    + "This is a sample article. Use the **admin dashboard** to write your own.\n\n"
                    + "```python\ndef vo2max(speed):\n    return 3.5 * speed\n```\n\n"
                    + "- Evidence-based\n- Data-driven\n- Athlete-focused\n",
                CoverImageUrl = null,
                Status = ArticleStatus.Published,
                CategoryId = category.Id,
                AuthorId = admin.Id,
                Language = "en",
                PublishedAt = DateTime.UtcNow,
                ArticleTags = new List<ArticleTag>(),
            };
            article.ArticleTags.Add(new ArticleTag { Article = article, Tag = tag });
            db.Articles.Add(article);
            await db.SaveChangesAsync(cancellationToken);
        }

        // zh-TW Sample article
        if (
            options.SeedSampleContent
            && admin is not null
            && !await db.Articles.AnyAsync(a => a.Language == "zh-TW", cancellationToken)
        )
        {
            var zhCategory = await db.Categories.FirstOrDefaultAsync(
                c => c.Language == "zh-TW",
                cancellationToken
            );
            if (zhCategory is not null)
            {
                var zhTag = new Tag
                {
                    Id = Guid.NewGuid(),
                    Name = "最大攝氧量",
                    Slug = "vo2max-zh",
                    Language = "zh-TW",
                };
                db.Tags.Add(zhTag);

                var zhArticle = new Article
                {
                    Id = Guid.NewGuid(),
                    Title = "歡迎來到 Sport Insight",
                    Slug = "welcome-to-sport-insight-zh",
                    Summary = "數據與運動科學如何在這個平台上相輔相成。",
                    ContentMarkdown =
                        "# 歡迎來到 Sport Insight\n\n"
                        + "這是一篇範例文章。請使用**管理後台**撰寫您自己的內容。\n\n"
                        + "- 實證導向\n- 數據驅動\n- 以運動員為核心\n",
                    CoverImageUrl = null,
                    Status = ArticleStatus.Published,
                    CategoryId = zhCategory.Id,
                    AuthorId = admin.Id,
                    Language = "zh-TW",
                    PublishedAt = DateTime.UtcNow,
                    ArticleTags = new List<ArticleTag>(),
                };
                zhArticle.ArticleTags.Add(new ArticleTag { Article = zhArticle, Tag = zhTag });
                db.Articles.Add(zhArticle);
                await db.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
