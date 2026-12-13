using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Redakas.Mediator.Tests;

public class CachingBehaviorHandle
{
    private static CachingBehavior<TMessage, string?> Create<TMessage>(
        ICacheResponsePolicy? policy = null
    )
        where TMessage : IMessage
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHybridCache();
        services.AddMediatorCaching();
        if (policy is not null)
        {
            services.AddSingleton(policy);
        }
        var provider = services.BuildServiceProvider();
        return ActivatorUtilities.CreateInstance<CachingBehavior<TMessage, string?>>(provider);
    }

    private static MessageHandlerDelegate<TMessage, string?> Counting<TMessage>(
        Func<string?> answer,
        Action called
    )
        where TMessage : IMessage =>
        (_, _) =>
        {
            called();
            return ValueTask.FromResult(answer());
        };

    [Fact]
    public async Task AnswersARepeatedQueryFromTheCache()
    {
        var behavior = Create<GetShopperName>();
        var calls = 0;
        var next = Counting<GetShopperName>(() => "Ada", () => calls++);
        var token = TestContext.Current.CancellationToken;

        var first = await behavior.Handle(new GetShopperName(1), next, token);
        var second = await behavior.Handle(new GetShopperName(1), next, token);

        first.ShouldBe("Ada");
        second.ShouldBe("Ada");
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task NeverCachesAResponseThePolicyRefuses()
    {
        var behavior = Create<GetShopperName>();
        var calls = 0;
        var next = Counting<GetShopperName>(() => null, () => calls++);
        var token = TestContext.Current.CancellationToken;

        var first = await behavior.Handle(new GetShopperName(2), next, token);
        var second = await behavior.Handle(new GetShopperName(2), next, token);

        first.ShouldBeNull();
        second.ShouldBeNull();
        calls.ShouldBe(2);
    }

    [Fact]
    public async Task UsesTheApplicationsPolicyInsteadOfTheDefault()
    {
        var policy = Substitute.For<ICacheResponsePolicy>();
        policy.ShouldCache(Arg.Any<object?>()).Returns(false);
        var behavior = Create<GetShopperName>(policy);
        var calls = 0;
        var next = Counting<GetShopperName>(() => "Ada", () => calls++);
        var token = TestContext.Current.CancellationToken;

        await behavior.Handle(new GetShopperName(3), next, token);
        await behavior.Handle(new GetShopperName(3), next, token);

        calls.ShouldBe(2);
    }

    [Fact]
    public async Task GivesEveryCallerJoinedToARefusedFetchTheSameResponse()
    {
        var behavior = Create<GetShopperName>();
        var release = new TaskCompletionSource();
        var calls = 0;
        MessageHandlerDelegate<GetShopperName, string?> next = async (_, _) =>
        {
            Interlocked.Increment(ref calls);
            await release.Task;
            return null;
        };
        var token = TestContext.Current.CancellationToken;

        var first = behavior.Handle(new GetShopperName(4), next, token).AsTask();
        var second = behavior.Handle(new GetShopperName(4), next, token).AsTask();
        release.SetResult();

        (await Task.WhenAll(first, second)).ShouldBe([null, null]);
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task PassesAMessageThatIsntCacheableStraightThrough()
    {
        var behavior = Create<RenameShopper>();
        var calls = 0;
        var next = Counting<RenameShopper>(() => "Grace", () => calls++);
        var token = TestContext.Current.CancellationToken;

        await behavior.Handle(new RenameShopper(1, "Grace"), next, token);
        await behavior.Handle(new RenameShopper(1, "Grace"), next, token);

        calls.ShouldBe(2);
    }

    [Fact]
    public async Task RefusesAProfileWithNoLifetimes()
    {
        var behavior = Create<GetShopperNameBriefly>();
        var next = Counting<GetShopperNameBriefly>(() => "Ada", () => { });

        var exception = await Should.ThrowAsync<InvalidOperationException>(async () =>
            await behavior.Handle(
                new GetShopperNameBriefly(1),
                next,
                TestContext.Current.CancellationToken
            )
        );

        exception.Message.ShouldContain("Missing");
    }

    [Fact]
    public void RefusesSettingsThatKeepACopyInMemoryLongerThanInTheCache()
    {
        var services = new ServiceCollection();
        services
            .AddMediatorCaching()
            .Configure(settings => settings.LocalExpiration = TimeSpan.FromHours(1));
        using var provider = services.BuildServiceProvider();

        var exception = Should.Throw<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<CachingSettings>>().Value
        );

        exception.Message.ShouldContain("LocalExpiration");
    }

    [Fact]
    public void GivesEachProfileItsOwnLifetimes()
    {
        var settings = new CachingSettings();

        var options = settings.EntryOptionsFor(CacheProfile.Short);

        options.Expiration.ShouldBe(TimeSpan.FromMinutes(1));
        options.LocalCacheExpiration.ShouldBe(TimeSpan.FromSeconds(15));
        settings
            .EntryOptionsFor(CacheProfile.Default)
            .Expiration.ShouldBe(TimeSpan.FromMinutes(10));
    }
}
