using FranchiseScore.Core.Dtos;
using FranchiseScore.Data.EfCore.Contexts;
using FranchiseScore.Data.EfCore.Repositories;
using FranchiseScore.Data.Interfaces.Factories;
using FranchiseScore.Data.Interfaces.Repositories;
using FranchiseScore.Data.Services.DI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FranchiseScore.Data.EfCore.DI
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddDataEfCoreServices(this IServiceCollection services, string connectionstring)
        {
            if (string.IsNullOrWhiteSpace(connectionstring))
            {
                throw new ArgumentException("Connection string cannot be null or empty.");
            }

            // DbContext
            services.AddDbContext<FranchiseDbContext>(option => option.UseSqlite(connectionstring));

            // Repositories
            services.AddKeyedScoped<IBaseRepository<IdNameDto>, DemographicRepository>("demographic");
            services.AddKeyedScoped<IBaseRepository<FranchiseDto>, FranchiseRepository>("franchise");
            services.AddKeyedScoped<IBaseRepository<IdNameDto>, GenreRepository>("genre");
            services.AddKeyedScoped<IBaseRepository<IdNameDto>, SourceRepository>("source");
            services.AddKeyedScoped<IBaseRepository<IdNameDto>, StudioRepository>("studio");
            services.AddKeyedScoped<IBaseRepository<IdNameDto>, ThemeRepository>("theme");
            services.AddKeyedScoped<IBaseRepository<TitleDto>, TitleRepository>("title");

            // Services
            services.AddScoped<IServiceActivator, ServiceActivator>();
            services.AddScoped<IKeyedServiceResolver, KeyedServiceResolver>();
            return services;
        }
    }
}
