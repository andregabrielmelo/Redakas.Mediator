namespace Redakas.Mediator.Caching;

/// <summary>
/// Decides whether <see cref="CachingBehavior{TMessage, TResponse}"/> stores a response. A response
/// it refuses (a failure, such as a not found for an id that doesn't exist yet) is returned but
/// never cached. The default, registered by <c>AddMediatorCaching</c> unless the application
/// registers its own, caches every response that isn't <see langword="null"/>.
/// </summary>
/// <example>
/// With Redakas.Results, never cache an error:
/// <code>
/// sealed class CacheOnlySuccesses : ICacheResponsePolicy
/// {
///     public bool ShouldCache(object? response) =&gt; response is not (null or IUnion { Value: Error });
/// }
/// </code>
/// </example>
public interface ICacheResponsePolicy
{
    bool ShouldCache(object? response);
}

internal sealed class CacheNonNullResponses : ICacheResponsePolicy
{
    public bool ShouldCache(object? response) => response is not null;
}
