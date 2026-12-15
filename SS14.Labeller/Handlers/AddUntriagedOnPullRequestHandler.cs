using SS14.Labeller.Labelling;
using SS14.Labeller.Labelling.Labels;
using SS14.Labeller.Models;

namespace SS14.Labeller.Handlers;

public class AddUntriagedOnPullRequestHandler(ILabelManager labelManager) : RequestHandlerBase<PullRequestEvent>
{
    protected override async Task HandleInternal(PullRequestEvent request, CancellationToken ct)
    {
        var pr = request.PullRequest;
        var labels = pr.Labels
                       .Select(x => x.Name)
                       .ToArray();

        if (!ContainsLabelsStartingWith(labels, "A:", "T:", "P"))
            await labelManager.EnsureLabeled(request, StatusLabel.Untriaged, ct);
    }

    private static bool ContainsLabelsStartingWith(IReadOnlyCollection<string?> labels, params string[] requiredStartedWith)
    {
        if (labels.Count == 0)
            return false;

        foreach (var startsWith in requiredStartedWith)
        {
            if (labels.All(x => x?.StartsWith(startsWith) != true))
                return false;
        }

        return true;
    }
}