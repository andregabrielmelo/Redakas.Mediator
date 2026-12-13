namespace Redakas.Mediator.Caching;

/// <summary>How long a cache entry lives: in the distributed cache, and in each instance's memory.</summary>
public sealed class CacheLifetime
{
    /// <summary>The whole lifetime of an entry, in the distributed cache (L2).</summary>
    public TimeSpan Expiration { get; set; }

    /// <summary>The lifetime in each instance's memory (L1); at most <see cref="Expiration"/>.</summary>
    public TimeSpan LocalExpiration { get; set; }

    internal bool IsValid =>
        Expiration > TimeSpan.Zero
        && LocalExpiration > TimeSpan.Zero
        && LocalExpiration <= Expiration;
}
