using Microsoft.Extensions.FileSystemGlobbing;
using SS14.Labeller.GitHubApi;
using SS14.Labeller.Labelling;
using SS14.Labeller.Labelling.Labels;
using SS14.Labeller.Models;

namespace SS14.Labeller.Handlers;

public class AddFileSpecificChangesLabelsOnPullRequestHandler(IGitHubApiClient client, ILabelManager labelManager) : RequestHandlerBase<PullRequestEvent>
{
    protected override async Task HandleInternal(PullRequestEvent request, CancellationToken ct)
    {
        var pr = request.PullRequest;

        var prNumber = pr.Number;

        var repository = request.Repository;

        var changedFiles = await client.GetChangedFiles(repository, prNumber, ct);

        await EnsureChangesLabels(ChangesLabel.Sprites, ["**/*.rsi/*.png"], request, changedFiles, ct: ct);
        await EnsureChangesLabels(ChangesLabel.Map, ["Resources/Maps/**/*.yml", "Resources/Prototypes/Maps/**/*.yml"], request, changedFiles, ct: ct);
        await EnsureChangesLabels(ChangesLabel.Ui, ["**/*.xaml*"], request, changedFiles, ct: ct);
        await EnsureChangesLabels(ChangesLabel.Shaders, ["**/*.sws"], request, changedFiles, ct: ct);
        await EnsureChangesLabels(ChangesLabel.Audio, ["**/*.ogg"], request, changedFiles, ct: ct);
        await EnsureChangesLabels(ChangesLabel.NoCSharp, ["**/*.cs"], request, changedFiles, isInverted: true, ct: ct);
    }

    private async Task EnsureChangesLabels(
        ChangesLabel label,
        string[] patterns,
        PullRequestEvent request,
        List<string> changedFiles,
        bool isInverted = false,
        CancellationToken ct = default
    )
    {
        var matcher = new Matcher();
        foreach (var pattern in patterns)
        {
            matcher = matcher.AddInclude(pattern);
        }

        // either we found and it is not inverted, or we did not and it is inverted
        if ((matcher.Match(changedFiles).HasMatches && !isInverted) || (!matcher.Match(changedFiles).HasMatches && isInverted))
            await labelManager.EnsureLabeled(request, label, ct);
        else
            await labelManager.EnsureNotLabeled(request, label, ct);
    }
}