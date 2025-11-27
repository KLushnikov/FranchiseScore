using FranchiseScore.Data.EfCore.Contexts;
using FranchiseScore.Data.EfCore.DI;
using FranchiseScore.Data.Interfaces.Factories;
using FranchiseScore.Math;
using FranchiseScore.Parser.MyAnimeList;
using FranchiseScore.Parser.Shikimori;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;

namespace FranchiseScore
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            var cts = new CancellationTokenSource();

            var services = new ServiceCollection();
            services.AddDataEfCoreServices($"Data Source=local.db");
            using var serviceProvider = services.BuildServiceProvider();

            var stopwatch = Stopwatch.StartNew();

            try
            {
                using var scope = serviceProvider.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<FranchiseDbContext>();
                await dbContext.Database.EnsureCreatedAsync(cts.Token);

                var serviceActivater = scope.ServiceProvider.GetRequiredService<IServiceActivator>();

                var topParser = (serviceActivater?.Create<TopParser>())
                    ?? throw new Exception("Failed to create TopParser");

                var bayesianAdjustment = (serviceActivater?.Create<BayesianAdjustment>())
                    ?? throw new Exception("Failed to create TopParser");

                var shikimoriCollection = (serviceActivater?.Create<ShikimoriCollection>())
                    ?? throw new Exception("Failed to create TopParser");

                //await topParser!.StartAsync(cts.Token);
                await bayesianAdjustment.UpdateFranchiseScoreBayesianAdjustment(cts.Token);
                await shikimoriCollection.CreateJsonCollection(true, cts.Token);
                Console.WriteLine("Parsing completed successfully");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex}");
                cts.Cancel();
            }
            finally
            {
                stopwatch.Stop();
                TimeSpan timeSpan = TimeSpan.FromMilliseconds(stopwatch.ElapsedMilliseconds);
                Console.WriteLine($"Finally: {timeSpan}");
            }
        }
    }
}
