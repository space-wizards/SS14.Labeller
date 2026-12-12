using Microsoft.Extensions.Options;
using SS14.Labeller.Configuration;
using SS14.Labeller.DiscourseApi;
using SS14.Labeller.GitHubApi;
using SS14.Labeller.Helpers;
using SS14.Labeller.Messages;
using SS14.Labeller.Models;

namespace SS14.Labeller.Handlers;

public class PostBreakingChangesOnPullRequestHandler(IGitHubApiClient client, IDiscourseClient discourseClient, IOptions<DiscourseConfig> config) : RequestHandlerBase<PullRequestEvent>
{
    private readonly DiscourseConfig _discourseConfig = config.Value;

    protected override async Task HandleInternal(PullRequestEvent request, CancellationToken ct)
    {
        if (request.EventType is not PullRequestEventType.ClosedMerged)
            return;

        var pr = request.PullRequest;

        var prNumber = pr.Number;

        var repository = request.Repository;

        if (!_discourseConfig.Enable)
            return;

        if (!BreakingChangesHelper.TryGetBreakingChanges(request.PullRequest.Body, out var breakingChanges))
            return;

        // Create a breaking changes topic.
        var topic = await discourseClient.CreateTopic(
            _discourseConfig.BreakingChangesCategoryId,
            StatusMessages.BreakingChangesTopicBody(request.PullRequest.Url, breakingChanges),
            request.PullRequest.Title,
            ct
        );

        var topicLink = _discourseConfig.Url + topic.PostUrl[1..];

        await client.AddComment(repository, prNumber, StatusMessages.BreakingChangesResponse(topicLink), ct);
    }
}