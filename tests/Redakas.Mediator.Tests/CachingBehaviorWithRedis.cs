using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;

namespace Redakas.Mediator.Tests;

/// <summary>
/// The behavior with HybridCache's distributed layer on a real Redis, as an application runs it:
/// a response one instance cached reaches another instance, whose in-process layer is empty.
/// HybridCache logs and skips a distributed layer that isn't reachable yet, so each instance
/// connects first, and the second reads only once the first one's entry is in Redis.
/// </summary>
[Trait(TestCategories.Name, TestCategories.RequiresDocker)]
public class CachingBehaviorWithRedis(RedisFixture redis) : IClassFixture<RedisFixture>
{
    // Each test gets its own key prefix, so tests never see each other's entries.
    private readonly string _instance = $"tests-{Guid.NewGuid():N}:";

    private async Task<(
        CachingBehavior<GetShopperName, string?> Behavior,
        IDistributedCache Redis
    )> NewInstanceAsync(CancellationToken cancellationToken)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redis.ConnectionString;
            options.InstanceName = _instance;
        });
        services.AddHybridCache();
        services.AddMediatorCaching();
        var provider = services.BuildServiceProvider();
        var distributed = provider.GetRequiredService<IDistributedCache>();
        await distributed.GetAsync("connect", cancellationToken);
        var behavior = ActivatorUtilities.CreateInstance<CachingBehavior<GetShopperName, string?>>(
            provider
        );
        return (behavior, distributed);
    }

    private static async Task WaitUntilStoredAsync(
        IDistributedCache redis,
        string key,
        CancellationToken cancellationToken
    )
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        while (await redis.GetAsync(key, timeout.Token) is null)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20), timeout.Token);
        }
    }

    [Fact]
    public async Task AnswersAnotherInstanceFromRedis()
    {
        var calls = 0;
        MessageHandlerDelegate<GetShopperName, string?> next = (_, _) =>
        {
            calls++;
            return ValueTask.FromResult<string?>("Ada");
        };
        var token = TestContext.Current.CancellationToken;

        var first = await NewInstanceAsync(token);
        var second = await NewInstanceAsync(token);

        await first.Behavior.Handle(new GetShopperName(1), next, token);
        await WaitUntilStoredAsync(first.Redis, new GetShopperName(1).CacheKey, token);
        var answer = await second.Behavior.Handle(new GetShopperName(1), next, token);

        answer.ShouldBe("Ada");
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task NeverStoresInRedisAResponseThePolicyRefuses()
    {
        var calls = 0;
        MessageHandlerDelegate<GetShopperName, string?> next = (_, _) =>
        {
            calls++;
            return ValueTask.FromResult<string?>(null);
        };
        var token = TestContext.Current.CancellationToken;

        var first = await NewInstanceAsync(token);
        var second = await NewInstanceAsync(token);

        await first.Behavior.Handle(new GetShopperName(2), next, token);
        await second.Behavior.Handle(new GetShopperName(2), next, token);

        calls.ShouldBe(2);
    }
}
