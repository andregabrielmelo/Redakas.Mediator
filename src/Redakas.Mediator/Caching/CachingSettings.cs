using Microsoft.Extensions.Caching.Hybrid;

namespace Redakas.Mediator.Caching;

/// <summary>
/// How long <see cref="CachingBehavior{TMessage, TResponse}"/> keeps entries, per
/// <see cref="CacheProfile"/>. Bind it from configuration (<c>Caching</c> by convention):
/// <c>services.AddMediatorCaching().BindConfiguration(CachingSettings.SectionName);</c>. Validated
/// at startup: every lifetime is positive, and none keeps a copy in memory longer than in the
/// distributed cache.
/// </summary>
public sealed class CachingSettings
{
    public const string SectionName = "Caching";

    /// <summary>The whole lifetime of an entry (L2), for <see cref="CacheProfile.Default"/>.</summary>
    public TimeSpan Expiration { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>
    /// The lifetime in each instance's memory (L1), for <see cref="CacheProfile.Default"/>. Short,
    /// because it bounds how long another instance can serve a copy after an invalidation. At most
    /// <see cref="Expiration"/>.
    /// </summary>
    public TimeSpan LocalExpiration { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>The other profiles' lifetimes, by <see cref="CacheProfile.Name"/>.</summary>
    public Dictionary<string, CacheLifetime> Profiles { get; set; } =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [CacheProfile.Short.Name] = new()
            {
                Expiration = TimeSpan.FromMinutes(1),
                LocalExpiration = TimeSpan.FromSeconds(15),
            },
            [CacheProfile.Long.Name] = new()
            {
                Expiration = TimeSpan.FromHours(1),
                LocalExpiration = TimeSpan.FromMinutes(5),
            },
        };

    /// <summary>The HybridCache lifetimes of <paramref name="profile"/>.</summary>
    /// <exception cref="InvalidOperationException">
    /// <see cref="Profiles"/> has no entry for <paramref name="profile"/>.
    /// </exception>
    public HybridCacheEntryOptions EntryOptionsFor(CacheProfile profile)
    {
        CacheLifetime lifetime;
        if (profile == CacheProfile.Default)
        {
            lifetime = new CacheLifetime
            {
                Expiration = Expiration,
                LocalExpiration = LocalExpiration,
            };
        }
        else if (!Profiles.TryGetValue(profile.Name, out lifetime!))
        {
            throw new InvalidOperationException(
                $"The cache profile '{profile.Name}' has no lifetimes: add it under {SectionName}:Profiles."
            );
        }

        return new HybridCacheEntryOptions
        {
            Expiration = lifetime.Expiration,
            LocalCacheExpiration = lifetime.LocalExpiration,
        };
    }
}
