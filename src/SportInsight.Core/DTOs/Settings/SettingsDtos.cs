namespace SportInsight.Core.DTOs.Settings;

public record SiteSettingsDto(bool RegistrationOpen);

public record UpdateSiteSettingsRequest(bool RegistrationOpen);
