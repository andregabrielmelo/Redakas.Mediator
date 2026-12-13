# Redakas.Mediator

Pipeline behaviors for
[martinothamar/Mediator](https://github.com/martinothamar/Mediator), the source-generated mediator
(not MediatR).

| Type | What it does |
|---|---|
| `LoggingBehavior<,>` | logs every request by **name only**, with how long it took (event ids 9001, 9002) |
| `CachingBehavior<,>` | caches the responses of `ICacheable` queries in HybridCache, with the query's key, tags and `CacheProfile` |
| `ICacheable`, `CacheProfile`, `CachingSettings` | what a cacheable query declares, and the lifetimes per profile |
| `ICacheResponsePolicy` | which responses may be stored (default: any that isn't `null`) |
| `AddMediatorDomainEventDispatcher()` | registers Redakas.SharedKernel's `MediatorDomainEventDispatcher` as its `IDomainEventDispatcher` |

## Setting it up

```csharp
services.AddMediator(options =>
{
    options.ServiceLifetime = ServiceLifetime.Scoped;
    options.Assemblies = [typeof(SomeHandler)];
    // Behaviors from this package work: the generator reads them from the referenced assembly.
    options.PipelineBehaviors = [typeof(LoggingBehavior<,>), typeof(CachingBehavior<,>)];
});

services.AddHybridCache();                         // plus a distributed cache (Redis) for L2
services.AddMediatorCaching().BindConfiguration(CachingSettings.SectionName);
services.AddMediatorDomainEventDispatcher();
```

## Caching

A query opts in:

```csharp
public sealed record GetUserQuery(int Id) : IQuery<Result<UserDto>>, ICacheable
{
    public string CacheKey => $"{nameof(GetUserQuery)}-{Id}";
    public IReadOnlyCollection<string> CacheTags => [$"users:{Id}"];
    public CacheProfile CacheProfile => CacheProfile.Short;   // optional
}
```

- **Keys come from the query** (its name plus everything the result depends on), **tags belong to
  the application**, and a write drops them with `HybridCache.RemoveByTagAsync`.
- **On a hit the handler doesn't run.** Never mark a query cacheable whose handler authorizes per
  caller, or whose result depends on the caller without the key saying so.
- **Lifetimes are settings,** per profile. `Default` uses `Caching:Expiration` (10 minutes) and
  `Caching:LocalExpiration` (1 minute); `Short` (1 minute, 15 seconds) and `Long` (1 hour, 5
  minutes) are under `Caching:Profiles:{Name}`. Add a profile with a name
  (`new CacheProfile("Hourly")`) and an entry in settings; a profile with no entry throws when used.
  The settings are validated at startup: positive lifetimes, never longer in memory than in L2.
- **Failures aren't cached** when you say what a failure is. With Redakas.Results:

  ```csharp
  sealed class CacheOnlySuccesses : ICacheResponsePolicy
  {
      public bool ShouldCache(object? response) => response is not (null or IUnion { Value: Error });
  }
  services.AddSingleton<ICacheResponsePolicy, CacheOnlySuccesses>();
  ```

  A refused response is returned to every caller joined to that fetch, and never stored.
- Responses are stored as JSON, so they must round-trip through System.Text.Json.

## Domain events

The dispatcher and the handler interface are Redakas.SharedKernel's, whose `IDomainEvent` is a
Mediator `INotification`; this package only registers the dispatcher:

```csharp
public sealed record UserRegistered(int UserId) : DomainEventBase;

public sealed class SendWelcome : IDomainEventHandler<UserRegistered> { ... }
```

`MediatorDomainEventDispatcher` publishes each event and clears them. A failing handler is logged
and never fails the caller: the change is already saved. Cancellation still stops it. Work that must
happen reliably needs a transactional outbox.

## Logging

The package's event ids are the 9000s. Never log a request's or response's contents: commands carry
passwords and tokens.

Copied from Cartly at `24db868` (`Web/Behaviors`, `UseCases/Caching`, `Infrastructure/Caching`), made independent of Cartly's result type and cache
tags.
