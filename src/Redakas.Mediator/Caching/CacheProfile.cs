namespace Redakas.Mediator.Caching;

/// <summary>
/// A named set of cache lifetimes (<see cref="ICacheable.CacheProfile"/>). <see cref="Default"/>
/// uses <see cref="CachingSettings.Expiration"/> and <see cref="CachingSettings.LocalExpiration"/>;
/// every other profile is looked up by name in <see cref="CachingSettings.Profiles"/>, which has
/// <see cref="Short"/> and <see cref="Long"/> to begin with. An application adds its own with a
/// name and an entry in its settings: <c>public static readonly CacheProfile Hourly = new("Hourly");</c>.
/// </summary>
/// <param name="Name">The profile's key in <see cref="CachingSettings.Profiles"/>.</param>
public readonly record struct CacheProfile(string Name)
{
    /// <summary>No specific profile: the default lifetimes (10 minutes, 1 in memory).</summary>
    public static readonly CacheProfile Default = new(nameof(Default));

    /// <summary>For data that goes stale quickly (1 minute, 15 seconds in memory).</summary>
    public static readonly CacheProfile Short = new(nameof(Short));

    /// <summary>For data that rarely changes (1 hour, 5 minutes in memory).</summary>
    public static readonly CacheProfile Long = new(nameof(Long));

    public override string ToString() => Name;
}
