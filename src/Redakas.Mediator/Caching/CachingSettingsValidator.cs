using Microsoft.Extensions.Options;

namespace Redakas.Mediator.Caching;

/// <summary>Every lifetime is positive, and none keeps a copy in memory longer than in L2.</summary>
internal sealed class CachingSettingsValidator : IValidateOptions<CachingSettings>
{
    public ValidateOptionsResult Validate(string? name, CachingSettings options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var failures = new List<string>();
        var defaults = new CacheLifetime
        {
            Expiration = options.Expiration,
            LocalExpiration = options.LocalExpiration,
        };
        if (!defaults.IsValid)
        {
            failures.Add(
                $"{CachingSettings.SectionName} needs a positive Expiration and a LocalExpiration no longer than it."
            );
        }
        foreach (var (profile, lifetime) in options.Profiles)
        {
            if (lifetime is null || !lifetime.IsValid)
            {
                failures.Add(
                    $"{CachingSettings.SectionName}:Profiles:{profile} needs a positive Expiration and a LocalExpiration no longer than it."
                );
            }
        }
        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
