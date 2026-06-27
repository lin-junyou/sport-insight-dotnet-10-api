namespace SportInsight.Core.Entities;

public class SiteSetting
{
    public Guid Id { get; set; }
    public bool RegistrationOpen { get; set; } = true;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
