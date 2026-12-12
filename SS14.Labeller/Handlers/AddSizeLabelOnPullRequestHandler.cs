using SS14.Labeller.Labelling;
using SS14.Labeller.Labelling.Labels;
using SS14.Labeller.Models;

namespace SS14.Labeller.Handlers;

public class AddSizeLabelOnPullRequestHandler(ILabelManager labelManager) : RequestHandlerBase<PullRequestEvent>
{
    protected override async Task HandleInternal(PullRequestEvent request, CancellationToken ct)
    {
        var pr = request.PullRequest;

        var totalDiff = pr.Additions + pr.Deletions;
        if (SizeLabel.TryGetLabelFor(totalDiff, out var sizeLabel))
        {
            await labelManager.EnsureLabeled(request, sizeLabel, ct);
        }
    }
}