namespace Redakas.Mediator.Caching;

/// <summary>
/// A query whose response <see cref="CachingBehavior{TMessage, TResponse}"/> caches in HybridCache.
/// Only responses <see cref="ICacheResponsePolicy"/> accepts are cached; the others always reach
/// the handler.
/// <para>
/// On a hit the handler doesn't run. Mark a query cacheable only when its result depends on
/// nothing but <see cref="CacheKey"/>, and its handler does no per-caller authorization. Every
/// write that changes the result must remove one of its <see cref="CacheTags"/>
/// (<c>HybridCache.RemoveByTagAsync</c>).
/// </para>
/// </summary>
public interface ICacheable
{
    /// <summary>Unique per result: the query's name plus everything the result depends on.</summary>
    string CacheKey { get; }

    /// <summary>
    /// What writes invalidate. Tags belong to the application (<c>users:42</c>, <c>users:list</c>):
    /// one write can change many cached results, and a tag reaches them without knowing their keys.
    /// </summary>
    IReadOnlyCollection<string> CacheTags { get; }

    /// <summary>How long the result lives; override it only to pick another profile.</summary>
    CacheProfile CacheProfile => CacheProfile.Default;
}
