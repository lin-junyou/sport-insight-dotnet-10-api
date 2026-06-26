using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SportInsight.Repository.Data;

/// <summary>
/// Design-time factory so `dotnet ef` can build the model without the API host.
/// Reads the connection string from the repo-root .env or environment variables —
/// no credentials are hard-coded. Set ConnectionStrings__Default (or
/// SPORTINSIGHT_DESIGN_CONNECTION) before running `dotnet ef`.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        // Best-effort load of a repo-root .env (walks up from the working dir).
        TryLoadDotEnv();

        var connection =
            Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? Environment.GetEnvironmentVariable("SPORTINSIGHT_DESIGN_CONNECTION");

        if (string.IsNullOrWhiteSpace(connection))
        {
            throw new InvalidOperationException(
                "No design-time connection string. Set ConnectionStrings__Default in .env "
                    + "or the SPORTINSIGHT_DESIGN_CONNECTION environment variable before running dotnet ef."
            );
        }

        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection).Options;
        return new AppDbContext(options);
    }

    private static void TryLoadDotEnv()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir is not null)
        {
            var envPath = Path.Combine(dir.FullName, ".env");
            if (File.Exists(envPath))
            {
                DotNetEnv.Env.Load(envPath);
                return;
            }
            dir = dir.Parent;
        }
    }
}
