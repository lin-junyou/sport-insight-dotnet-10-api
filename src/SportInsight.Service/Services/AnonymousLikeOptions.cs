namespace SportInsight.Service.Services;

public class AnonymousLikeOptions
{
    public const string SectionName = "AnonymousLike";

    /// <summary>
    /// Secret pepper mixed into the IP hash before storage.
    /// Defaults to the original compile-time constant so existing hashes stay valid
    /// when the setting is absent. Override via <c>ANONYMOUSLIKE__PEPPER</c>.
    /// </summary>
    public string Pepper { get; set; } = "SportInsight-AnonymousLike-v1";
}
