namespace SS14.Labeller.Configuration;

/// <summary>
/// Config of how specific repository requests should be handled. Includes blacklisting specific labels, label mappings, and blacklisting specific handlers.
/// </summary>
public class PerRepositoryConfig
{
    public const string Name = "PerRepositoryConfig";

    public Dictionary<string, SpecificRepositoryHandlingConfig> RepositoryHandlingConfigs { get; set; } = new();
}

public class SpecificRepositoryHandlingConfig
{
    /// <summary>
    /// Handlers that should not be executed for specific repository.
    /// </summary>
    public string[] BlacklistedHandlers { get; set; } = [];
}