namespace Redakas.Mediator.Tests;

internal sealed record GetShopperName(int Id) : IQuery<string?>, ICacheable
{
    public string CacheKey => $"{nameof(GetShopperName)}-{Id}";

    public IReadOnlyCollection<string> CacheTags => [$"shoppers:{Id}"];
}

internal sealed record GetShopperNameBriefly(int Id) : IQuery<string?>, ICacheable
{
    public string CacheKey => $"{nameof(GetShopperNameBriefly)}-{Id}";

    public IReadOnlyCollection<string> CacheTags => [];

    public CacheProfile CacheProfile => new("Missing");
}

internal sealed record RenameShopper(int Id, string Name) : ICommand<string?>;
