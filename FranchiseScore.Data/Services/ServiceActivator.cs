using FranchiseScore.Data.Interfaces.Factories;
using Microsoft.Extensions.DependencyInjection;

namespace FranchiseScore.Data.Services.DI
{
    public sealed class ServiceActivator(IServiceProvider serviceProvider) : IServiceActivator
    {
        private readonly IServiceProvider _serviceProvider = serviceProvider;

        public T Create<T>(params object[] args) 
            => ActivatorUtilities.CreateInstance<T>(_serviceProvider, args);
    }
}
