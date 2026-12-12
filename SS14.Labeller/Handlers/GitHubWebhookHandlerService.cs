using Microsoft.Extensions.Options;
using SS14.Labeller.Configuration;
using SS14.Labeller.Models;

namespace SS14.Labeller.Handlers;

public sealed class GitHubWebhookHandlerService(
    IReadOnlyDictionary<Type, RequestHandlerBase[]> handlersByHandledType, 
    IOptions<PerRepositoryConfig> perRepositoryOptions
)
{
    public async Task Handle(EventBase @event, CancellationToken ct)
    {
        var repositoryFullName = @event.Repository.ToString();

        if(!perRepositoryOptions.Value.RepositoryHandlingConfigs.TryGetValue(repositoryFullName, out var config))
            return;

        if (handlersByHandledType.TryGetValue(@event.GetType(), out var handlers))
        {
            foreach (var handler in handlers)
            {
                var handlerName = handler.GetType().Name;
                if (config.BlacklistedHandlers.Contains(handlerName))
                    continue;

                await handler.Handle(@event, ct);
            }
        }
    }
}