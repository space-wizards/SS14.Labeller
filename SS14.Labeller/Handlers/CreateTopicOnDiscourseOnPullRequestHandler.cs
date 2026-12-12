using Microsoft.Extensions.Options;
using SS14.Labeller.Configuration;
using SS14.Labeller.DiscourseApi;
using SS14.Labeller.GitHubApi;
using SS14.Labeller.Labelling.Labels;
using SS14.Labeller.Messages;
using SS14.Labeller.Models;
using SS14.Labeller.Repository;

namespace SS14.Labeller.Handlers;

public class CreateTopicOnDiscourseOnPullRequestHandler(
    IGitHubApiClient client,
    IDiscourseClient discourseClient,
    IDiscourseTopicsRepository topicsRepository,
    IOptions<DiscourseConfig> config
    ) : RequestHandlerBase<PullRequestEvent>
{
    private readonly DiscourseConfig _discourseConfig = config.Value;

    protected override async Task HandleInternal(PullRequestEvent request, CancellationToken ct)
    {
        if (request.EventType != PullRequestEventType.Labelled)
            return;

        var pr = request.PullRequest;

        var prNumber = pr.Number;

        var repoOwner = request.Repository.Owner.Login;
        var repoName = request.Repository.Name;

        // basic labels
        var repository = request.Repository;

        if (!_discourseConfig.Enable)
            return;

        // ReSharper disable once NullableWarningSuppressionIsUsed
        if (request.Label?.Name != StatusLabel.UndergoingDiscussion)
            return;

        var exists = await topicsRepository.HasTopic(repoOwner, repoName, prNumber, ct);
        if (exists)
        {
            // need to make a new discussion.
            var topic = await discourseClient.CreateTopic(
                _discourseConfig.DiscussionCategoryId,
                StatusMessages.DiscourseTopicBody(request.PullRequest.Url),
                request.PullRequest.Title,
                ct
            );

            var topicLink = _discourseConfig.Url + topic.PostUrl[1..];

            await client.AddComment(repository, prNumber, StatusMessages.StartedDiscussionResponse(topicLink), ct);

            await discourseClient.ApplyTags(topic.TopicId, ct, _discourseConfig.Tagging.PrOpenTag);

            await topicsRepository.Add(repoOwner, repoName, prNumber, topic.TopicId, ct);
        }
    }
}