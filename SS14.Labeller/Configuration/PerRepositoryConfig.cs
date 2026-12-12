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
    /// Labels that should not be added to issues / PRs for specific repository.
    /// </summary>
    public string[] BlacklistedLabels { get; set; } = [];

    /// <summary>
    /// Mapping from source code label name to the one that should actually be assigned for specific repository.
    /// </summary>
    public Dictionary<string, string> LabelMappings { get; set; } = new();

    /// <summary>
    /// Handlers that should not be executed for specific repository.
    /// </summary>
    public string[] BlacklistedHandlers { get; set; } = [];
}