using SS14.Labeller.GitHubApi;
using SS14.Labeller.Labelling;
using SS14.Labeller.Labelling.Labels;
using SS14.Labeller.Models;

namespace SS14.Labeller.Handlers;

public class AddReviewRequestedOnPullRequestHandler(ILabelManager labelManager, IGitHubApiClient client) : RequestHandlerBase<PullRequestEvent>
{
    protected override async Task HandleInternal(PullRequestEvent request, CancellationToken ct)
    {
        if (request.EventType != PullRequestEventType.ReviewRequested)
            return;

        // basic labels
        var repository = request.Repository;

        if (await client.IsMaintainer(request.RequestedReviewer!.Login, repository, ct))
        {
            await labelManager.EnsureLabeled(request, StageOfWorkLabel.RequireReview, ct);
        }
    }
}