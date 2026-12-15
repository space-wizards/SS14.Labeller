using NUnit.Framework;
using SS14.Labeller.Configuration;
using SS14.Labeller.Helpers;

namespace SS14.Labeller.Tests.Helpers;

[Category("Unit")]
public class BreakingChangesHelperTests
{
    private readonly BreakingChangesRegexConfig _emptyOverrides = new();
    private const string SectionHeader = "## Breaking changes\r\n";

    [TestCase("N/A")]
    [TestCase("n/A")]
    [TestCase("n/a")]
    [TestCase("N.A.")]
    [TestCase("N.A")]
    [TestCase("N.a")]
    [TestCase("NA")]
    [TestCase("`N/A`")]
    [TestCase("- N/A")]
    [TestCase("None")]
    [TestCase("none")]
    [TestCase("None.")]
    [TestCase("**None**")]
    [TestCase("None needed")]
    [TestCase("Nil")]
    [TestCase("null")]
    [TestCase("Nothing")]
    [TestCase("No")]
    [TestCase("Nope")]
    [TestCase("Not applicable")]
    [TestCase("Not needed")]
    [TestCase("No changes")]
    [TestCase("No breaking changes")]
    [TestCase("No response")]
    [TestCase("_No response_")]
    [TestCase("TBD")]
    [TestCase("TODO")]
    [TestCase("-")]
    [TestCase("--")]
    [TestCase("...")]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase(" ? ")]
    public void TryGetBreakingChanges_PlaceholderContent_ReturnsFalse(string content)
    {
        // Arrange
        var body = SectionHeader + content;

        // Act
        var result = BreakingChangesHelper.TryGetBreakingChanges(body, _emptyOverrides, out var breakingChanges);

        // Assert
        Assert.That(result, Is.False);
        Assert.That(breakingChanges, Is.Null);
    }

    [TestCase("Removed the old LoadMap API.")]
    [TestCase("None of the existing maps will load anymore.")]
    [TestCase("n/a support was removed")]
    [TestCase("LootSystem.cs was renamed to LootPicker.cs.")]
    [TestCase("- Loot system API changed")]
    public void TryGetBreakingChanges_MeaningfulContent_ReturnsTrue(string content)
    {
        // Arrange
        var body = SectionHeader + content;

        // Act
        var result = BreakingChangesHelper.TryGetBreakingChanges(body, _emptyOverrides, out var breakingChanges);

        // Assert
        Assert.That(result, Is.True);
        Assert.That(breakingChanges, Is.EqualTo(content));
    }

    [TestCase("N/A")]
    [TestCase("n/a")]
    [TestCase("N.A.")]
    [TestCase("None")]
    [TestCase("**None**")]
    [TestCase("_No response_")]
    [TestCase("-")]
    [TestCase("...")]
    [TestCase("")]
    [TestCase("   ")]
    public void HasMeaningfulContent_PlaceholderContent_ReturnsFalse(string content)
    {
        Assert.That(BreakingChangesHelper.HasMeaningfulContent(content, _emptyOverrides), Is.False);
    }

    [TestCase("Removed the old Solutions API.")]
    [TestCase("None of the existing maps will load anymore.")]
    [TestCase("N/A tag support was removed")]
    [TestCase("`VaporComponent` added to all entities with solution.")]
    public void HasMeaningfulContent_RealContent_ReturnsTrue(string content)
    {
        Assert.That(BreakingChangesHelper.HasMeaningfulContent(content, _emptyOverrides), Is.True);
    }

    [Test]
    public void TryGetBreakingChanges_NullBody_ReturnsFalse()
    {
        var hasBreakingChanges = BreakingChangesHelper.TryGetBreakingChanges(null, _emptyOverrides, out var result);

        Assert.That(hasBreakingChanges, Is.False);
        Assert.That(result, Is.Null);
    }

    [Test]
    public void TryGetBreakingChanges_MissingSection_ReturnsFalse()
    {
        // Arrange
        const string body = "## About the PR\r\nNothing to see here.";

        // Act
        var result = BreakingChangesHelper.TryGetBreakingChanges(body, _emptyOverrides, out _);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public void TryGetBreakingChanges_CommentedOutPlaceholder_ReturnsFalse()
    {
        // Arrange
        const string body = SectionHeader + "<!-- List any breaking changes. -->\r\n<!-- N/A -->";

        // Act
        var result = BreakingChangesHelper.TryGetBreakingChanges(body, _emptyOverrides, out _);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public void TryGetBreakingChanges_StopsAtChangelogSection()
    {
        // Arrange
        const string body = SectionHeader + "Removed the old LoadMap API.\r\n\r\n**Changelog**\r\n- fix: something";

        // Act
        var result = BreakingChangesHelper.TryGetBreakingChanges(body, _emptyOverrides,  out var breakingChanges);

        // Assert
        Assert.That(result, Is.True);
        Assert.That(breakingChanges, Is.EqualTo("Removed the old LoadMap API."));
    }

    [Test]
    public void TryGetBreakingChanges_CustomSectionRegex_ExtractsContent()
    {
        var regexes = new BreakingChangesRegexConfig
        {
            SectionRegexOverride = @"^Compatibility:\s*(?<breakingChanges>.*?)$",
        };

        var result = BreakingChangesHelper.TryGetBreakingChanges(
            "Compatibility:\r\nRemoved the old LoadMap API.",
            regexes,
            out var breakingChanges
        );

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(breakingChanges, Is.EqualTo("Removed the old LoadMap API."));
        });
    }

    [Test]
    public void TryGetBreakingChanges_CustomSectionRegex_ExtractsAllBreakingChangeEntries()
    {
        const string body = """
                            ## Release Notes
                            New feature: Added a new physics API.

                            Breaking Change: Removed the old LoadMap API.
                            All callers must use the replacement API.

                            Bugfix: Fixed entity anchoring.

                            Breaking Change: Renamed the transform field.

                            Internal: Reworked component storage.

                            ## Migrations
                            Migration instructions.
                            """;
        var regexes = new BreakingChangesRegexConfig
        {
            SectionRegexOverride =
                @"^\s*Breaking Change\s*:\s*(?<breakingChanges>.*?)(?=^\s*(?:New feature|Bugfix|Other|Internal|Breaking Change)\s*:|^##\s|\z)",
        };

        var result = BreakingChangesHelper.TryGetBreakingChanges(body, regexes, out var breakingChanges);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(
                breakingChanges,
                Is.EqualTo(
                    "Removed the old LoadMap API.\nAll callers must use the replacement API.\n\nRenamed the transform field."
                )
            );
        });
    }

    [Test]
    public void TryGetBreakingChanges_CustomMarkdownCommentRemovalRegex_RemovesContent()
    {
        var regexes = new BreakingChangesRegexConfig
        {
            MarkdownCommentRemovalRegexOverride = @"\{\{.*?\}\}",
        };

        var result = BreakingChangesHelper.TryGetBreakingChanges(
            SectionHeader + "{{ Remove this }}Removed the old LoadMap API.",
            regexes,
            out var breakingChanges
        );

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(breakingChanges, Is.EqualTo("Removed the old LoadMap API."));
        });
    }

    [Test]
    public void TryGetBreakingChanges_CustomMeaningfulContentRegex_RejectsOtherwiseMeaningfulContent()
    {
        var regexes = new BreakingChangesRegexConfig
        {
            MeaningfulContentRegexOverride = @"^YES$",
        };

        var result = BreakingChangesHelper.TryGetBreakingChanges(
            SectionHeader + "No",
            regexes,
            out var breakingChanges
        );

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(breakingChanges, Is.Null);
        });
    }

    [Test]
    public void TryGetBreakingChanges_CustomPlaceholderContentRegex_RejectsContent()
    {
        var regexes = new BreakingChangesRegexConfig
        {
            PlaceholderContentRegexOverride = @"^UNCHANGED$",
        };

        var result = BreakingChangesHelper.TryGetBreakingChanges(
            SectionHeader + "UNCHANGED",
            regexes,
            out var breakingChanges
        );

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(breakingChanges, Is.Null);
        });
    }
}
