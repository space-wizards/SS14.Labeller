using SS14.Labeller.GitHubApi;
using SS14.Labeller.Labelling;
using SS14.Labeller.Labelling.Labels;
using SS14.Labeller.Models;

namespace SS14.Labeller.Handlers;

public class AddTargetBranchOnPullRequestHandler(ILabelManager labelManager, IGitHubApiClient client) : RequestHandlerBase<PullRequestEvent>
{
    protected override async Task HandleInternal(PullRequestEvent request, CancellationToken ct)
    {
        if (request.EventType != PullRequestEventType.Opened)
            return;

        var pr = request.PullRequest;

        var repository = request.Repository;

        var targetBranch = pr.Base.Ref;
        if (targetBranch == "stable")
            await labelManager.EnsureLabeled(request, BranchLabel.Stable, ct);
        else if (targetBranch == "staging")
            await labelManager.EnsureLabeled(request, BranchLabel.Staging, ct);

        var isMaintainer = await client.IsMaintainer(pr.User.Login, repository, ct);
        if (isMaintainer)
            await labelManager.EnsureLabeled(request, StatusLabel.Approved, ct);

        await labelManager.EnsureLabeled(request, StageOfWorkLabel.RequireReview, ct);
    }
}