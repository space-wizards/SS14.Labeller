using Microsoft.Extensions.Options;
using SS14.Labeller.Configuration;
using SS14.Labeller.DiscourseApi;
using SS14.Labeller.Models;
using SS14.Labeller.Repository;

namespace SS14.Labeller.Handlers;

public class CloseTopicOnDiscourseOnPullRequestHandler(IDiscourseClient discourseClient, IDiscourseTopicsRepository topicsRepository, IOptions<DiscourseConfig> config) : RequestHandlerBase<PullRequestEvent>
{
    private readonly DiscourseConfig _discourseConfig = config.Value;

    protected override async Task HandleInternal(PullRequestEvent request, CancellationToken ct)
    {
        if (request.EventType != PullRequestEventType.ClosedRejected && request.EventType != PullRequestEventType.ClosedMerged)
            return;

        var pr = request.PullRequest;

        var prNumber = pr.Number;

        var repoOwner = request.Repository.Owner.Login;
        var repoName = request.Repository.Name;

        var discussion = await topicsRepository.FindTopicIdForDiscussion(repoOwner, repoName, prNumber, ct);

        if (discussion is not null)
        {
            var tag = request.EventType switch
            {
                PullRequestEventType.ClosedMerged => _discourseConfig.Tagging.PrMergedTag,
                PullRequestEventType.ClosedRejected => _discourseConfig.Tagging.PrClosedTag,
                _ => throw new ArgumentOutOfRangeException(nameof(request.EventType), request.EventType, null)
            };

            await discourseClient.ApplyTags(discussion.Value, ct, tag);
        }
    }
}