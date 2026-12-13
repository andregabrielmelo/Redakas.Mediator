using Mediator;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Redakas.Mediator.Logging;

namespace Redakas.Mediator.Caching;

/// <summary>
/// Caches the responses of <see cref="ICacheable"/> queries in HybridCache, with the query's key,
/// tags and <see cref="CacheProfile"/> lifetimes. Only responses the <see cref="ICacheResponsePolicy"/>
/// accepts are stored: the others are returned but never cached, so they always reach the handler.
/// Concurrent misses for one key share one handler call. Misses are logged at Debug, by key.
/// </summary>
/// <remarks>
/// Register it after <c>AddMediatorCaching()</c> and HybridCache, in Mediator's options:
/// <c>options.PipelineBehaviors = [typeof(LoggingBehavior&lt;,&gt;), typeof(CachingBehavior&lt;,&gt;)];</c>.
/// HybridCache stores entries as JSON, so a cached response must round-trip through
/// System.Text.Json.
/// </remarks>
public sealed class CachingBehavior<TMessage, TResponse>(
    HybridCache cache,
    IOptions<CachingSettings> settings,
    ICacheResponsePolicy policy,
    ILogger<CachingBehavior<TMessage, TResponse>> logger
) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    private readonly HybridCache _cache = cache;
    private readonly IOptions<CachingSettings> _settings = settings;
    private readonly ICacheResponsePolicy _policy = policy;
    private readonly ILogger<CachingBehavior<TMessage, TResponse>> _logger = logger;

    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(next);
        if (message is not ICacheable cacheable)
        {
            return await next(message, cancellationToken).ConfigureAwait(false);
        }

        try
        {
            return await _cache
                .GetOrCreateAsync(
                    cacheable.CacheKey,
                    (message, next, logger: _logger, policy: _policy, cacheable.CacheKey),
                    static async (state, token) =>
                    {
                        // The factory only runs on a miss.
                        LogMessages.CacheMiss(state.logger, state.CacheKey);
                        var response = await state.next(state.message, token).ConfigureAwait(false);
                        return state.policy.ShouldCache(response)
                            ? response
                            : throw new NotCachedException(response);
                    },
                    _settings.Value.EntryOptionsFor(cacheable.CacheProfile),
                    cacheable.CacheTags,
                    cancellationToken: cancellationToken
                )
                .ConfigureAwait(false);
        }
        catch (NotCachedException notCached)
        {
            // HybridCache stores nothing when the factory throws, and every caller joined to this
            // fetch gets the same exception, so they all get the same uncached response.
            return notCached.Response;
        }
    }

    // HybridCache stores whatever its factory returns and has no "don't store this" result, so a
    // factory that must not store a response throws it out, and Handle catches it. Exceptions as
    // control flow, on purpose: the tests cover joined callers too.
    private sealed class NotCachedException(TResponse response) : Exception
    {
        public TResponse Response { get; } = response;
    }
}
