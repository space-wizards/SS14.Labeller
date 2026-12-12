using SS14.Labeller.GitHubApi;
using SS14.Labeller.Labelling.Labels;
using SS14.Labeller.Messages;
using SS14.Labeller.Models;

namespace SS14.Labeller.Handlers;

public class AddTriagingMissionFailedOnPullRequestHandler(IGitHubApiClient client) : RequestHandlerBase<PullRequestEvent>
{
    protected override async Task HandleInternal(PullRequestEvent request, CancellationToken ct)
    {
        if (request.EventType != PullRequestEventType.ClosedMerged)
            return;

        var pr = request.PullRequest;

        var prNumber = pr.Number;

        var labels = pr.Labels
                       .Select(x => x.Name)
                       .ToArray();

        // basic labels
        var repository = request.Repository;
        if (labels.Contains(StatusLabel.Untriaged))
        {
            await client.AddComment(repository, prNumber, StatusMessages.UntriagedPullRequestMergedComment, ct);
        }
    }
}