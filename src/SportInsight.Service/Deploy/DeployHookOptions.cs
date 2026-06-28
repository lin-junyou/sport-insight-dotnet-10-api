namespace SportInsight.Service.Deploy;

public class DeployHookOptions
{
    public const string SectionName = "DeployHook";
    public string Url { get; set; } = "";

    /// <summary>
    /// Time window (in seconds) to coalesce rapid deploy-hook triggers into one request.
    /// Defaults to 60 s.
    /// </summary>
    public int DebounceSeconds { get; set; } = 60;
}
