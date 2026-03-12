using Kaoses.Core.SqlData.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Kaoses.Core.SqlData.Migrations
{
    /// <summary>
    /// Hosted service that runs migrations automatically during application startup.
    /// </summary>
    public class MigrationHostedService : IHostedService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<MigrationHostedService>? _logger;

        public MigrationHostedService(IServiceProvider serviceProvider, ILogger<MigrationHostedService>? logger = null)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var migrator = scope.ServiceProvider.GetService(typeof(IMigrationService)) as IMigrationService;
                if (migrator is null)
                {
                    _logger?.LogDebug("No IMigrationService registered; skipping migrations.");
                    return;
                }

                _logger?.LogInformation("Starting database migrations...");
                await migrator.MigrateAsync(cancellationToken).ConfigureAwait(false);
                _logger?.LogInformation("Database migrations completed.");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "An error occurred while applying migrations.");
                throw;
            }
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            // Nothing to do on stop.
            return Task.CompletedTask;
        }
    }
}
