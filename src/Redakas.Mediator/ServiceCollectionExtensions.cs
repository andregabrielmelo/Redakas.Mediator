using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Redakas.Mediator.Caching;
using Redakas.SharedKernel;

namespace Redakas.Mediator;

/// <summary>Registers what the behaviors and the dispatcher need.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// What <see cref="CachingBehavior{TMessage, TResponse}"/> needs besides HybridCache, which the
    /// application adds (<c>services.AddHybridCache()</c>): the settings, validated at startup, and
    /// the default <see cref="ICacheResponsePolicy"/> unless one is registered. Bind the settings
    /// on the returned builder: <c>.BindConfiguration(CachingSettings.SectionName)</c>.
    /// </summary>
    public static OptionsBuilder<CachingSettings> AddMediatorCaching(
        this IServiceCollection services
    )
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddSingleton<ICacheResponsePolicy, CacheNonNullResponses>();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<
                IValidateOptions<CachingSettings>,
                CachingSettingsValidator
            >()
        );
        return services.AddOptions<CachingSettings>().ValidateOnStart();
    }

    /// <summary>
    /// Registers Redakas.SharedKernel's <see cref="MediatorDomainEventDispatcher"/> as the
    /// <see cref="IDomainEventDispatcher"/>, scoped like Mediator's default lifetime.
    /// </summary>
    public static IServiceCollection AddMediatorDomainEventDispatcher(
        this IServiceCollection services
    )
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddScoped<IDomainEventDispatcher, MediatorDomainEventDispatcher>();
        return services;
    }
}
