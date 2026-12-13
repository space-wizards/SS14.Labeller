namespace SS14.Labeller.Configuration;

/// <summary>
/// Config of how specific repository requests should be handled. Includes blacklisting specific labels, label mappings, and blacklisting specific handlers.
/// </summary>
public class PerRepositoryConfig : Dictionary<string, SpecificRepositoryHandlingConfig>
{
    public const string Name = "PerRepositoryConfig";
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

    /// <summary>
    /// Regex patterns used to parse breaking changes from this repository's pull request bodies.
    /// Unspecified patterns use the default patterns.
    /// </summary>
    public BreakingChangesRegexConfig BreakingChangesRegexes { get; set; } = new();
}

public class BreakingChangesRegexConfig
{
    /// <summary>
    /// Pattern used to capture a breaking changes section.
    /// It must contain a named "breakingChanges" group.
    /// </summary>
    public string? SectionRegexOverride { get; set; }

    /// <summary>
    /// Pattern used to remove comments before parsing actual breaking changes section text.
    /// </summary>
    public string? MarkdownCommentRemovalRegexOverride { get; set; }

    /// <summary>
    /// Pattern used to detect meaningful content inside breaking changes section.
    /// Used to exclude text like 'None' or 'N/A' from being published.
    /// </summary>
    public string? MeaningfulContentRegexOverride { get; set; }

    /// <summary>
    /// Pattern used to recognize placeholder-only content in breaking changes section.
    /// </summary>
    public string? PlaceholderContentRegexOverride { get; set; }
}