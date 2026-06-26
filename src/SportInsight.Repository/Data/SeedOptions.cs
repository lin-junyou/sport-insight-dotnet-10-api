namespace SportInsight.Repository.Data;

public class SeedOptions
{
    public const string SectionName = "Seed";

    // No default credentials: the admin account is only seeded when both
    // AdminEmail and AdminPassword are supplied via configuration / .env.
    public string AdminEmail { get; set; } = string.Empty;
    public string AdminPassword { get; set; } = string.Empty;
    public string AdminDisplayName { get; set; } = "Sport Insight Admin";
    public bool SeedSampleContent { get; set; } = true;
}
