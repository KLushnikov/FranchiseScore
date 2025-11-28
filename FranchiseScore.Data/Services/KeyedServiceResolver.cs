using FranchiseScore.Data.Interfaces.Factories;
using Microsoft.Extensions.DependencyInjection;

namespace FranchiseScore.Data.Services.DI
{
    public sealed class KeyedServiceResolver(IKeyedServiceProvider provider) : IKeyedServiceResolver
    {
        private readonly IKeyedServiceProvider _provider = provider;

        public T? Resolver<T>(object? serviceKey)
            => _provider.GetKeyedService<T>(serviceKey);
    }
}
