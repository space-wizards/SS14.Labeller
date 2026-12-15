using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace SS14.Labeller.Helpers;

/// <summary>
/// Parses the "Breaking Changes" section out of a pull request body.
/// </summary>
public static partial class BreakingChangesHelper
{
    // Regex explanation:
    // ^ start of new line
    // ## markdown header symbols
    // \s+ at least one whitespace character
    // Breaking Changes
    // \s* optional white space
    // \r?\n line break
    // (?<breakingChanges>.*?) Capture everything inside the section, captured group is named 'breakingChanges'
    // (?=^##\s|^#\s|\Z) stops when
    //   ^## next section or
    //   ^# next higher level section or
    //   **Changelog** backwards compability for the previously used section header
    //   \z end of text
    [GeneratedRegex(@"^##\s+Breaking Changes\s*\r?\n(?<breakingChanges>.*?)(?=^##\s|^#\s|^\*\*Changelog\*\*|\z)", RegexOptions.Multiline | RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex BreakingChangesRegex();

    /// <summary>
    /// Regex for removing markdown comments before parsing the breaking changes section.
    /// </summary>
    [GeneratedRegex(@"<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex MarkdownCommentRemovalRegex();

    /// <summary>
    /// Matches any letter or digit to detect meaningful text content,
    /// as opposed to only punctuation/whitespace/symbols.
    /// </summary>
    [GeneratedRegex(@"[\p{L}\p{N}]")]
    private static partial Regex MeaningfulContentRegex();

    /// <summary>
    /// Matches content that is nothing but a "there are no breaking changes" placeholder, such as <c>N/A</c>,
    /// <c>None</c>, <c>Nothing</c> etc. People routinely leave one of these in the breaking changes section
    /// instead of leaving it blank, sadly.
    /// </summary>
    /// <remarks>
    /// The pattern is fully anchored with <c>^</c> and <c>$</c>, so the entire section has to be the placeholder
    /// for it to match. Whitespace, punctuation and symbols are allowed on both sides via <c>[\s\p{P}\p{S}]*</c>.
    /// </remarks>
    [GeneratedRegex(@"^[\s\p{P}\p{S}]*(?:n\s*[./]?\s*a\.?|none(?:\s+needed)?|nil|null|nothing|no|nope|not\s+(?:applicable|needed|required)|no\s+(?:breaking\s+)?changes?|no\s+response|tbd|tba|todo)[\s\p{P}\p{S}]*$", RegexOptions.IgnoreCase)]
    private static partial Regex PlaceholderContentRegex();

    /// <summary>
    /// Returns <see langword="true"/> when the supplied breaking changes section contains actual content,
    /// as opposed to being empty or containing only punctuation or a placeholder such as "N/A" or "None".
    /// </summary>
    public static bool HasMeaningfulContent(string breakingChanges)
    {
        var content = breakingChanges.Trim();

        // Nothing but whitespace, punctuation or symbols, for example "-", "..." or an empty list item.
        if (!MeaningfulContentRegex().IsMatch(content))
            return false;

        // Only a placeholder such as "N/A", "None" or "_No response_".
        return !PlaceholderContentRegex().IsMatch(content);
    }

    /// <summary>
    /// Attempts to extract the "Breaking Changes" section from the supplied pull request body.
    /// </summary>
    /// <param name="prBody">The pull request body to parse, may be <see langword="null"/>.</param>
    /// <param name="breakingChanges">The trimmed breaking changes section.</param>
    /// <returns>
    /// <see langword="true"/> when the body contains a breaking changes section with meaningful content,
    /// otherwise <see langword="false"/>.
    /// </returns>
    public static bool TryGetBreakingChanges(
        string? prBody,
        [NotNullWhen(true)] out string? breakingChanges
    )
    {
        breakingChanges = null;

        if (string.IsNullOrWhiteSpace(prBody))
            return false;

        // Remove markdown comments (e.g. the ones from the PR template).
        prBody = MarkdownCommentRemovalRegex().Replace(prBody, string.Empty);

        // Match the breaking changes section.
        var match = BreakingChangesRegex().Match(prBody);
        if (!match.Success || !match.Groups.TryGetValue("breakingChanges", out var breakingChangesMatch))
            return false; // No breaking changes found.

        var content = breakingChangesMatch.Value.Trim();

        if (!HasMeaningfulContent(content))
            return false;

        breakingChanges = content;
        return true;
    }
}
