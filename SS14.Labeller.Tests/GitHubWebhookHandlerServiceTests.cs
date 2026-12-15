using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using NSubstitute;
using NUnit.Framework;
using SS14.Labeller.Configuration;
using SS14.Labeller.Handlers;
using SS14.Labeller.Models;

namespace SS14.Labeller.Tests;

public class GitHubWebhookHandlerServiceTests
{
    [Test]
    public void Registry_RegistersAllPullRequestHandlers()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();

        services.RegisterDependencies(configuration);

        var expectedHandlerTypes = typeof(RequestHandlerBase).Assembly
                                                            .GetTypes()
                                                            .Where(type => !type.IsAbstract)
                                                            .Where(type => typeof(RequestHandlerBase<PullRequestEvent>).IsAssignableFrom(type));
        var registeredHandlerTypes = services
            .Where(descriptor => descriptor.ServiceType == typeof(RequestHandlerBase))
            .Select(descriptor => descriptor.ImplementationType)
            .Where(type => type != null);

        Assert.That(registeredHandlerTypes, Is.SupersetOf(expectedHandlerTypes));
    }

    [Test]
    public void Registry_BindsPerRepositoryRegexes()
    {
        const string sectionRegex = "^Compatibility:(?<breakingChanges>.*)$";
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["PerRepositoryConfig:owner/repository:BreakingChangesRegexes:SectionRegexOverride"] = sectionRegex,
            })
            .Build();

        services.RegisterDependencies(configuration);
        using var provider = services.BuildServiceProvider();

        var repositoryConfig = provider.GetRequiredService<IOptions<PerRepositoryConfig>>().Value;

        Assert.Multiple(() =>
        {
            Assert.That(repositoryConfig, Contains.Key("owner/repository"));
            Assert.That(
                repositoryConfig["owner/repository"].BreakingChangesRegexes.SectionRegexOverride,
                Is.EqualTo(sectionRegex)
            );
        });
    }

    [Test]
    public async Task Handle_NoHandlersForEventType_DoesNotCallHandlers()
    {
        var handler = CreateHandler<PullRequestEvent>();
        var service = CreateService(handler, CreateConfig("Fildrance/space-station-14"));

        await service.Handle(CreateEvent(), CancellationToken.None);

        await handler.DidNotReceiveWithAnyArgs().Handle(default!, default);
    }

    [Test]
    public async Task Handle_HandlerIsBlacklisted_DoesNotCallHandler()
    {
        var blacklistedHandler = CreateHandler<BlacklistedIssuesHandler, IssuesEvent>();
        var allowedHandler = CreateHandler<AllowedIssuesHandler, IssuesEvent>();
        var service = CreateService(
            CreateConfig("Fildrance/space-station-14", blacklistedHandler.GetType().Name),
            blacklistedHandler,
            allowedHandler
        );

        await service.Handle(CreateEvent(), CancellationToken.None);

        await blacklistedHandler.DidNotReceiveWithAnyArgs().Handle(default!, default);
        await allowedHandler.ReceivedWithAnyArgs(1).Handle(default!, default);
    }

    [Test]
    public async Task Handle_MultipleHandlers_CallsEachWithEventAndCancellationToken()
    {
        var firstHandler = CreateHandler<IssuesEvent>();
        var secondHandler = CreateHandler<IssuesEvent>();
        var service = CreateService(
            CreateConfig("Fildrance/space-station-14"),
            firstHandler,
            secondHandler
        );
        var @event = CreateEvent();
        using var cancellationTokenSource = new CancellationTokenSource();

        await service.Handle(@event, cancellationTokenSource.Token);

        await firstHandler.Received(1).Handle(@event, cancellationTokenSource.Token);
        await secondHandler.Received(1).Handle(@event, cancellationTokenSource.Token);
    }

    private static RequestHandlerBase CreateHandler<TEvent>() where TEvent : EventBase
    {
        return CreateHandler<RequestHandlerBase, TEvent>();
    }

    private static THandler CreateHandler<THandler, TEvent>()
        where THandler : RequestHandlerBase
        where TEvent : EventBase
    {
        var handler = Substitute.For<THandler>();
        handler.CanHandleType.Returns(typeof(TEvent));
        handler.Handle(Arg.Any<EventBase>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        return handler;
    }

    #region Factory methods

    

    private static GitHubWebhookHandlerService CreateService(
        RequestHandlerBase handler,
        IOptions<PerRepositoryConfig> options
    )
    {
        return CreateService(options, handler);
    }

    private static GitHubWebhookHandlerService CreateService(
        IOptions<PerRepositoryConfig> options,
        params RequestHandlerBase[] handlers
    )
    {
        var handlersByType = handlers.GroupBy(x => x.CanHandleType)
                                     .ToDictionary(x => x.Key, x => x.ToArray());

        return new GitHubWebhookHandlerService(handlersByType, options);
    }

    private static IOptions<PerRepositoryConfig> CreateConfig(
        string repository,
        params string[] blacklistedHandlers
    )
    {
        return Options.Create(new PerRepositoryConfig
        {
            [repository] = new SpecificRepositoryHandlingConfig
            {
                BlacklistedHandlers = blacklistedHandlers,
            },
        });
    }

    private static IssuesEvent CreateEvent()
    {
        return new IssuesEvent
        {
            Action = "opened",
            Repository = new GithubRepo
            {
                Owner = new User { Login = "Fildrance" },
                Name = "space-station-14",
            },
            Issue = new Issue { Number = 1 },
        };
    }
    #endregion

    #region Stubs

    public abstract class BlacklistedIssuesHandler : RequestHandlerBase;

    public abstract class AllowedIssuesHandler : RequestHandlerBase;

    #endregion

}
